using System.IO;
using System.Text;

namespace UDES.DisplayControl.Services;

public static class AppPaths
{
    private static readonly object LogLock = new();

    public static string DataDirectory { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "UDES Display Control");

    public static string BaseDataDir => DataDirectory;

    public static string MediaDirectory { get; } = Path.Combine(DataDirectory, "Media");

    public static string DatabasePath { get; } = Path.Combine(DataDirectory, "udes_pantalla.db");

    public static string JsonMirrorPath { get; } = Path.Combine(DataDirectory, "playlist_config.json");

    public static string ErrorLogPath { get; } = Path.Combine(BaseDataDir, "error_log.txt");

    public static void EnsureDirectories()
    {
        Directory.CreateDirectory(DataDirectory);
        Directory.CreateDirectory(MediaDirectory);
    }

    public static void LogError(string context, Exception? ex, string? extraMessage = null)
    {
        try
        {
            Directory.CreateDirectory(BaseDataDir);
            var sb = new StringBuilder();
            sb.AppendLine("================================================================================");
            sb.AppendLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [{context}]");
            if (!string.IsNullOrWhiteSpace(extraMessage))
            {
                sb.AppendLine($"Detalle: {extraMessage}");
            }
            if (ex != null)
            {
                sb.AppendLine($"Mensaje: {ex.Message}");
                sb.AppendLine("StackTrace:");
                sb.AppendLine(ex.ToString());
            }

            lock (LogLock)
            {
                File.AppendAllText(ErrorLogPath, sb.ToString(), Encoding.UTF8);
            }
        }
        catch
        {
            // Evitar fallo secundario al escribir diagnóstico
        }
    }
}
