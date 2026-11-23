using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace UDES.DisplayControl.Services;

public static class BrandAssetService
{
    public static void EnsureAssetsAvailable()
    {
        try
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string localAssetsDir = Path.Combine(baseDir, "Assets");
            string rootLogoPath = Path.Combine(baseDir, "logo_udes.png");

            bool hasAllLocal =
                File.Exists(Path.Combine(localAssetsDir, "logo_udes_color.png")) &&
                File.Exists(Path.Combine(localAssetsDir, "logo_udes_blanco.png")) &&
                File.Exists(Path.Combine(localAssetsDir, "escudo_udes.png")) &&
                File.Exists(Path.Combine(localAssetsDir, "app_icon.ico"));

            if (!hasAllLocal)
            {
                string? scriptPath = ResolveExtractionScriptPath(baseDir, localAssetsDir);
                string? pdfPath = ResolveManualPdfPath(baseDir);

                if (!string.IsNullOrWhiteSpace(scriptPath) && !string.IsNullOrWhiteSpace(pdfPath))
                {
                    Directory.CreateDirectory(localAssetsDir);
                    string psExe = Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.Windows),
                        "System32", "WindowsPowerShell", "v1.0", "powershell.exe");

                    if (File.Exists(psExe))
                    {
                        var psi = new ProcessStartInfo
                        {
                            FileName = psExe,
                            Arguments = $"-NoProfile -ExecutionPolicy Bypass -File \"{scriptPath}\" -PdfPath \"{pdfPath}\" -OutputDir \"{localAssetsDir.TrimEnd('\\')}\" -AppOutputDir \"{baseDir.TrimEnd('\\')}\"",
                            CreateNoWindow = true,
                            UseShellExecute = false
                        };
                        using var proc = Process.Start(psi);
                        proc?.WaitForExit(20000);
                    }
                }
            }

            // Garantizar logo_udes.png en la carpeta del ejecutable si escudo_udes.png está disponible
            string localEscudo = Path.Combine(localAssetsDir, "escudo_udes.png");
            if (!File.Exists(rootLogoPath))
            {
                if (File.Exists(localEscudo))
                {
                    File.Copy(localEscudo, rootLogoPath, overwrite: false);
                }
                else
                {
                    TryExtractEmbeddedResourceToFile("escudo_udes.png", rootLogoPath);
                }
            }

            EnsureOfficialAppIconFile(Path.Combine(localAssetsDir, "app_icon.ico"));
        }
        catch
        {
            // Continuar con recursos embebidos o respaldo vectorial institucional
        }
    }

    public static string? EnsureOfficialAppIconFile(string? targetIcoPath = null)
    {
        try
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string destination = string.IsNullOrWhiteSpace(targetIcoPath)
                ? Path.Combine(baseDir, "Assets", "app_icon.ico")
                : targetIcoPath;

            if (File.Exists(destination))
            {
                return destination;
            }

            string? destDir = Path.GetDirectoryName(destination);
            if (!string.IsNullOrWhiteSpace(destDir))
            {
                Directory.CreateDirectory(destDir);
            }

            string? existingIco = FindExistingAssetPath("app_icon.ico");
            if (!string.IsNullOrWhiteSpace(existingIco) && File.Exists(existingIco))
            {
                File.Copy(existingIco, destination, overwrite: false);
                return destination;
            }

            string? escudoPath = FindExistingAssetPath("escudo_udes.png");
            if (!string.IsNullOrWhiteSpace(escudoPath) && File.Exists(escudoPath))
            {
                using var shield = new Bitmap(escudoPath);
                WriteMultiResolutionIco(shield, destination);
                return destination;
            }

            try
            {
                var packUri = new Uri("pack://application:,,,/Assets/escudo_udes.png", UriKind.Absolute);
                var info = System.Windows.Application.GetResourceStream(packUri);
                if (info != null)
                {
                    using var stream = info.Stream;
                    using var shield = new Bitmap(stream);
                    WriteMultiResolutionIco(shield, destination);
                    return destination;
                }
            }
            catch
            {
                // Usar respaldo vectorial si no existe recurso embebido
            }

            WriteMultiResolutionIco(null, destination);
            return destination;
        }
        catch
        {
            return null;
        }
    }

    private static void WriteMultiResolutionIco(Bitmap? shieldBitmap, string outputIcoPath)
    {
        int[] sizes = { 32, 64, 128 };
        var pngFrames = new List<byte[]>(sizes.Length);

        var udesBlue = System.Drawing.Color.FromArgb(255, 1, 76, 151);    // #014C97
        var udesGold = System.Drawing.Color.FromArgb(255, 206, 162, 132); // #CEA284

        foreach (int size in sizes)
        {
            using var frame = new Bitmap(size, size, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(frame))
            {
                g.SmoothingMode = SmoothingMode.HighQuality;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.Clear(udesBlue);

                float borderWidth = Math.Max(2.0f, size / 16.0f);
                float half = borderWidth / 2.0f;
                using var goldPen = new System.Drawing.Pen(udesGold, borderWidth);
                g.DrawRectangle(goldPen, half, half, size - borderWidth, size - borderWidth);

                if (shieldBitmap != null)
                {
                    float pad = Math.Max(3.0f, size * 0.12f);
                    float availW = size - pad * 2.0f;
                    float availH = size - pad * 2.0f;
                    float scale = Math.Min(availW / shieldBitmap.Width, availH / shieldBitmap.Height);
                    float drawW = shieldBitmap.Width * scale;
                    float drawH = shieldBitmap.Height * scale;
                    float drawX = (size - drawW) / 2.0f;
                    float drawY = (size - drawH) / 2.0f;
                    g.DrawImage(shieldBitmap, drawX, drawY, drawW, drawH);
                }
                else
                {
                    using var font = new Font("Segoe UI", size * 0.45f, System.Drawing.FontStyle.Bold, GraphicsUnit.Pixel);
                    using var brush = new SolidBrush(System.Drawing.Color.White);
                    var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                    g.DrawString("U", font, brush, new RectangleF(0, 0, size, size), sf);
                }
            }

            using var ms = new MemoryStream();
            frame.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
            pngFrames.Add(ms.ToArray());
        }

        using var fs = new FileStream(outputIcoPath, FileMode.Create, FileAccess.Write);
        using var bw = new BinaryWriter(fs);

        bw.Write((ushort)0);
        bw.Write((ushort)1);
        bw.Write((ushort)sizes.Length);

        int offset = 6 + (16 * sizes.Length);
        for (int i = 0; i < sizes.Length; i++)
        {
            int size = sizes[i];
            byte[] data = pngFrames[i];

            bw.Write((byte)(size >= 256 ? 0 : size));
            bw.Write((byte)(size >= 256 ? 0 : size));
            bw.Write((byte)0);
            bw.Write((byte)0);
            bw.Write((ushort)1);
            bw.Write((ushort)32);
            bw.Write((uint)data.Length);
            bw.Write((uint)offset);
            offset += data.Length;
        }

        foreach (byte[] data in pngFrames)
        {
            bw.Write(data);
        }
    }

    public static ImageSource LoadLogoColor()
    {
        return LoadBrandImage("logo_udes_color.png") ?? CreateFallbackBrandEmblem(isWhiteText: false);
    }

    public static ImageSource LoadLogoBlanco()
    {
        return LoadBrandImage("logo_udes_blanco.png") ?? CreateFallbackBrandEmblem(isWhiteText: true);
    }

    public static ImageSource LoadEscudo(bool preferExecutableRootLogoUdes = false)
    {
        if (preferExecutableRootLogoUdes)
        {
            string rootLogo = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logo_udes.png");
            var rootImg = TryLoadFileBitmap(rootLogo);
            if (rootImg != null)
            {
                return rootImg;
            }
        }

        return LoadBrandImage("escudo_udes.png") ?? CreateFallbackShieldEmblem();
    }

    public static Icon CreateInstitutionalTrayIcon()
    {
        try
        {
            string? icoPath = FindExistingAssetPath("app_icon.ico");
            if (!string.IsNullOrWhiteSpace(icoPath) && File.Exists(icoPath))
            {
                using var fs = File.OpenRead(icoPath);
                return new Icon(fs, 32, 32);
            }
        }
        catch
        {
            // Continuar con carga desde PNG o respaldo
        }

        try
        {
            string? path = FindExistingAssetPath("escudo_udes.png");
            if (!string.IsNullOrWhiteSpace(path) && File.Exists(path))
            {
                using var src = new Bitmap(path);
                using var iconBmp = new Bitmap(32, 32);
                using (var g = Graphics.FromImage(iconBmp))
                {
                    g.SmoothingMode = SmoothingMode.HighQuality;
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.Clear(System.Drawing.Color.FromArgb(1, 76, 151));
                    using var pen = new System.Drawing.Pen(System.Drawing.Color.FromArgb(206, 162, 132), 2.0f);
                    g.DrawRectangle(pen, 1, 1, 29, 29);
                    g.DrawImage(src, new Rectangle(4, 4, 24, 24));
                }
                IntPtr hIcon = iconBmp.GetHicon();
                try
                {
                    return (Icon)Icon.FromHandle(hIcon).Clone();
                }
                finally
                {
                    DestroyIcon(hIcon);
                }
            }
        }
        catch
        {
            // Usar icono generado institucionalmente
        }

        using var fallback = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(fallback))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(System.Drawing.Color.FromArgb(1, 76, 151));
            using var pen = new System.Drawing.Pen(System.Drawing.Color.FromArgb(206, 162, 132), 2.5f);
            g.DrawRectangle(pen, 2, 2, 27, 27);
            using var font = new Font("Segoe UI", 10f, System.Drawing.FontStyle.Bold);
            using var brush = new SolidBrush(System.Drawing.Color.White);
            var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString("U", font, brush, new RectangleF(0, 0, 32, 32), sf);
        }

        IntPtr hFallback = fallback.GetHicon();
        try
        {
            return (Icon)Icon.FromHandle(hFallback).Clone();
        }
        finally
        {
            DestroyIcon(hFallback);
        }
    }

    [System.Runtime.InteropServices.DllImport("user32.dll", SetLastError = true)]
    private static extern bool DestroyIcon(IntPtr hIcon);

    private static ImageSource? LoadBrandImage(string fileName)
    {
        try
        {
            var packUri = new Uri($"pack://application:,,,/Assets/{fileName}", UriKind.Absolute);
            var streamInfo = System.Windows.Application.GetResourceStream(packUri);
            if (streamInfo != null)
            {
                using var stream = streamInfo.Stream;
                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.StreamSource = stream;
                bmp.EndInit();
                bmp.Freeze();
                return bmp;
            }
        }
        catch
        {
            // Continuar búsqueda en disco
        }

        string? diskPath = FindExistingAssetPath(fileName);
        return string.IsNullOrWhiteSpace(diskPath) ? null : TryLoadFileBitmap(diskPath);
    }

    private static string? FindExistingAssetPath(string fileName)
    {
        string baseDir = AppDomain.CurrentDomain.BaseDirectory;
        var candidates = new[]
        {
            Path.Combine(baseDir, "Assets", fileName),
            Path.Combine(baseDir, fileName),
            Path.GetFullPath(Path.Combine(baseDir, "..", "..", "..", "Assets", fileName)),
            Path.GetFullPath(Path.Combine(baseDir, "..", "..", "..", "..", "Assets", fileName)),
            Path.GetFullPath(Path.Combine(baseDir, "..", "..", "src", "UDES.DisplayControl", "Assets", fileName))
        };

        return candidates.FirstOrDefault(File.Exists);
    }

    private static string? ResolveExtractionScriptPath(string baseDir, string localAssetsDir)
    {
        var candidates = new[]
        {
            Path.Combine(localAssetsDir, "Extract-BrandAssets.ps1"),
            Path.GetFullPath(Path.Combine(baseDir, "..", "..", "..", "Assets", "Extract-BrandAssets.ps1")),
            Path.GetFullPath(Path.Combine(baseDir, "..", "..", "..", "..", "Assets", "Extract-BrandAssets.ps1")),
            Path.GetFullPath(Path.Combine(baseDir, "..", "..", "src", "UDES.DisplayControl", "Assets", "Extract-BrandAssets.ps1"))
        };

        return candidates.FirstOrDefault(File.Exists);
    }

    private static string? ResolveManualPdfPath(string baseDir)
    {
        var candidates = new[]
        {
            Path.Combine(baseDir, "manual-de-marca-udes.pdf"),
            Path.Combine(baseDir, "Manual de Marca UDES.pdf"),
            Path.GetFullPath(Path.Combine(baseDir, "..", "..", "docs", "referencias", "manual-de-marca-udes.pdf")),
            Path.GetFullPath(Path.Combine(baseDir, "..", "..", "..", "..", "..", "docs", "referencias", "manual-de-marca-udes.pdf")),
            Path.GetFullPath(Path.Combine(baseDir, "..", "..", "..", "..", "..", "..", "docs", "referencias", "manual-de-marca-udes.pdf"))
        };

        return candidates.FirstOrDefault(File.Exists);
    }

    private static void TryExtractEmbeddedResourceToFile(string assetFileName, string destinationPath)
    {
        try
        {
            var packUri = new Uri($"pack://application:,,,/Assets/{assetFileName}", UriKind.Absolute);
            var info = System.Windows.Application.GetResourceStream(packUri);
            if (info == null) return;
            using var inStream = info.Stream;
            using var outStream = File.Create(destinationPath);
            inStream.CopyTo(outStream);
        }
        catch
        {
            // Ignorar si no existe recurso embebido
        }
    }

    private static BitmapImage? TryLoadFileBitmap(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            return null;
        }

        try
        {
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.UriSource = new Uri(path, UriKind.Absolute);
            bmp.EndInit();
            bmp.Freeze();
            return bmp;
        }
        catch
        {
            return null;
        }
    }

    private static DrawingImage CreateFallbackShieldEmblem()
    {
        var group = new DrawingGroup();
        var blueBrush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(1, 76, 151));
        var goldBrush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(206, 162, 132));
        var whiteBrush = System.Windows.Media.Brushes.White;

        var shieldGeom = Geometry.Parse("M 10,8 L 90,8 L 90,64 C 90,88 50,108 50,108 C 50,108 10,88 10,64 Z");
        group.Children.Add(new GeometryDrawing(blueBrush, new System.Windows.Media.Pen(goldBrush, 3.5), shieldGeom));

        var innerGeom = Geometry.Parse("M 18,16 L 82,16 L 82,62 C 82,81 50,97 50,97 C 50,97 18,81 18,62 Z");
        group.Children.Add(new GeometryDrawing(null, new System.Windows.Media.Pen(whiteBrush, 2.0), innerGeom));

        var eagleWingGeom = Geometry.Parse("M 24,45 L 42,50 L 50,34 L 58,50 L 76,45 L 60,58 L 64,74 L 50,65 L 36,74 L 40,58 Z");
        group.Children.Add(new GeometryDrawing(whiteBrush, null, eagleWingGeom));

        var img = new DrawingImage(group);
        img.Freeze();
        return img;
    }

    private static DrawingImage CreateFallbackBrandEmblem(bool isWhiteText)
    {
        var group = new DrawingGroup();
        var shieldColor = isWhiteText
            ? System.Windows.Media.Brushes.White
            : new SolidColorBrush(System.Windows.Media.Color.FromRgb(1, 76, 151));
        var accentBrush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(206, 162, 132));

        var shieldGeom = Geometry.Parse("M 6,6 L 44,6 L 44,34 C 44,46 25,56 25,56 C 25,56 6,46 6,34 Z");
        group.Children.Add(new GeometryDrawing(shieldColor, new System.Windows.Media.Pen(accentBrush, 2.0), shieldGeom));

        var bar1 = new RectangleGeometry(new Rect(54, 12, 110, 10));
        var bar2 = new RectangleGeometry(new Rect(54, 28, 92, 10));
        var bar3 = new RectangleGeometry(new Rect(54, 44, 52, 6));
        group.Children.Add(new GeometryDrawing(shieldColor, null, bar1));
        group.Children.Add(new GeometryDrawing(shieldColor, null, bar2));
        group.Children.Add(new GeometryDrawing(accentBrush, null, bar3));

        var img = new DrawingImage(group);
        img.Freeze();
        return img;
    }
}
