using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using UDES.DisplayControl.Models;

namespace UDES.DisplayControl.Services;

public sealed record MediaRetentionResult(int RemovedPlaylistItems, int DeletedFilesCount, long FreedBytes);

public static class MediaRetentionService
{
    public static (int FileCount, long TotalBytes) GetMediaFolderStats()
    {
        try
        {
            AppPaths.EnsureDirectories();
            if (!Directory.Exists(AppPaths.MediaDirectory))
            {
                return (0, 0);
            }

            var files = Directory.GetFiles(AppPaths.MediaDirectory, "*", SearchOption.TopDirectoryOnly);
            long totalBytes = 0;
            foreach (string file in files)
            {
                try
                {
                    totalBytes += new FileInfo(file).Length;
                }
                catch
                {
                    // Ignorar archivos inaccesibles al calcular tamaño
                }
            }

            return (files.Length, totalBytes);
        }
        catch
        {
            return (0, 0);
        }
    }

    public static MediaRetentionResult ApplyRetentionPolicy(
        int retentionDays,
        ObservableCollection<MediaItem> playlist,
        DatabaseService db,
        Action? beforeFileDelete = null)
    {
        if (retentionDays <= 0)
        {
            return new MediaRetentionResult(0, 0, 0);
        }

        AppPaths.EnsureDirectories();
        DateTime cutoffUtc = DateTime.UtcNow.AddDays(-retentionDays);

        string mediaDirFull = Path.GetFullPath(AppPaths.MediaDirectory)
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;

        string? protectedPausePath = null;
        try
        {
            var config = db.GetScreenConfig();
            if (!string.IsNullOrWhiteSpace(config.PauseImagePath))
            {
                protectedPausePath = Path.GetFullPath(config.PauseImagePath);
            }
        }
        catch
        {
            protectedPausePath = null;
        }

        var expiredItems = new List<MediaItem>();
        var expiredCandidateFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var item in playlist)
        {
            if (string.IsNullOrWhiteSpace(item.FilePath))
            {
                continue;
            }

            string fullPath;
            try
            {
                fullPath = Path.GetFullPath(item.FilePath);
            }
            catch
            {
                continue;
            }

            if (!fullPath.StartsWith(mediaDirFull, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (protectedPausePath != null &&
                string.Equals(fullPath, protectedPausePath, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            DateTime effectiveAddedUtc = ResolveItemCreatedUtc(item, fullPath);
            if (effectiveAddedUtc < cutoffUtc)
            {
                expiredItems.Add(item);
                expiredCandidateFiles.Add(fullPath);
            }
        }

        if (expiredItems.Count > 0)
        {
            var expiredIds = expiredItems.Select(x => x.Id).ToList();
            foreach (var expired in expiredItems)
            {
                playlist.Remove(expired);
            }

            for (int i = 0; i < playlist.Count; i++)
            {
                playlist[i].DisplayOrder = i + 1;
            }

            db.DeleteMediaItems(expiredIds);
            beforeFileDelete?.Invoke();
        }

        var stillReferencedPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (!string.IsNullOrWhiteSpace(protectedPausePath))
        {
            stillReferencedPaths.Add(protectedPausePath);
        }

        foreach (var item in playlist)
        {
            if (string.IsNullOrWhiteSpace(item.FilePath))
            {
                continue;
            }

            try
            {
                stillReferencedPaths.Add(Path.GetFullPath(item.FilePath));
            }
            catch
            {
                // Ignorar rutas inválidas
            }
        }

        int deletedFilesCount = 0;
        long freedBytes = 0;

        if (Directory.Exists(AppPaths.MediaDirectory))
        {
            string[] mediaFiles;
            try
            {
                mediaFiles = Directory.GetFiles(AppPaths.MediaDirectory, "*", SearchOption.TopDirectoryOnly);
            }
            catch
            {
                mediaFiles = Array.Empty<string>();
            }

            foreach (string file in mediaFiles)
            {
                string fullFile;
                try
                {
                    fullFile = Path.GetFullPath(file);
                }
                catch
                {
                    continue;
                }

                if (stillReferencedPaths.Contains(fullFile))
                {
                    continue;
                }

                bool isExpiredReferenced = expiredCandidateFiles.Contains(fullFile);
                bool isExpiredOrphan = !isExpiredReferenced && File.GetCreationTimeUtc(fullFile) < cutoffUtc;

                if (!isExpiredReferenced && !isExpiredOrphan)
                {
                    continue;
                }

                try
                {
                    long len = new FileInfo(fullFile).Length;
                    File.Delete(fullFile);
                    deletedFilesCount++;
                    freedBytes += len;
                }
                catch
                {
                    // Continuar si el archivo está en uso o bloqueado
                }
            }
        }

        return new MediaRetentionResult(expiredItems.Count, deletedFilesCount, freedBytes);
    }

    private static DateTime ResolveItemCreatedUtc(MediaItem item, string fullPath)
    {
        DateTime? parsedCreated = null;
        if (!string.IsNullOrWhiteSpace(item.CreatedAt) &&
            DateTime.TryParse(
                item.CreatedAt,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out DateTime dt))
        {
            parsedCreated = dt;
        }

        DateTime? diskCreated = null;
        if (File.Exists(fullPath))
        {
            try
            {
                diskCreated = File.GetCreationTimeUtc(fullPath);
            }
            catch
            {
                diskCreated = null;
            }
        }

        if (parsedCreated.HasValue && diskCreated.HasValue)
        {
            return parsedCreated.Value >= diskCreated.Value ? parsedCreated.Value : diskCreated.Value;
        }

        return parsedCreated ?? diskCreated ?? DateTime.UtcNow;
    }
}
