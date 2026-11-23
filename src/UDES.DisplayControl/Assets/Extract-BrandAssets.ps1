param(
    [string]$PdfPath = "",
    [string]$OutputDir = "",
    [string]$AppOutputDir = ""
)

$ErrorActionPreference = "Stop"

$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
if ([string]::IsNullOrWhiteSpace($OutputDir)) {
    $OutputDir = $scriptDir
}

if ([string]::IsNullOrWhiteSpace($PdfPath)) {
    $repoRoot = [System.IO.Path]::GetFullPath((Join-Path $scriptDir "..\..\.."))
    $candidate1 = Join-Path $repoRoot "docs\referencias\manual-de-marca-udes.pdf"
    $candidate2 = Join-Path $repoRoot "Manual de Marca UDES.pdf"
    if (Test-Path -LiteralPath $candidate1) {
        $PdfPath = $candidate1
    }
    elseif (Test-Path -LiteralPath $candidate2) {
        $PdfPath = $candidate2
    }
}

if ([string]::IsNullOrWhiteSpace($PdfPath) -or -not (Test-Path -LiteralPath $PdfPath)) {
    Write-Error "No se encontro el archivo docs/referencias/manual-de-marca-udes.pdf."
    exit 1
}

if (-not (Test-Path -LiteralPath $OutputDir)) {
    New-Item -ItemType Directory -Path $OutputDir -Force | Out-Null
}

Add-Type -AssemblyName System.Drawing
Add-Type -AssemblyName System.Runtime.WindowsRuntime

$null = [Windows.Storage.StorageFile, Windows.Storage, ContentType = WindowsRuntime]
$null = [Windows.Data.Pdf.PdfDocument, Windows.Data.Pdf, ContentType = WindowsRuntime]
$null = [Windows.Data.Pdf.PdfPageRenderOptions, Windows.Data.Pdf, ContentType = WindowsRuntime]
$null = [Windows.Storage.Streams.InMemoryRandomAccessStream, Windows.Storage.Streams, ContentType = WindowsRuntime]

$asTaskGenericMethod = ([System.WindowsRuntimeSystemExtensions].GetMethods() | Where-Object {
    $_.Name -eq 'AsTask' -and
    $_.IsGenericMethodDefinition -and
    $_.GetParameters().Count -eq 1 -and
    $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1'
}) | Select-Object -First 1

$asTaskActionMethod = ([System.WindowsRuntimeSystemExtensions].GetMethods() | Where-Object {
    $_.Name -eq 'AsTask' -and
    -not $_.IsGenericMethodDefinition -and
    $_.GetParameters().Count -eq 1 -and
    $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncAction'
}) | Select-Object -First 1

function Await-WinRtOperation($WinRtTask, [Type]$ResultType) {
    $netTask = $asTaskGenericMethod.MakeGenericMethod($ResultType).Invoke($null, @($WinRtTask))
    $netTask.Wait() | Out-Null
    return $netTask.Result
}

function Await-WinRtAction($WinRtAction) {
    $netTask = $asTaskActionMethod.Invoke($null, @($WinRtAction))
    $netTask.Wait() | Out-Null
}

function Render-PdfPageBitmap($pdfDoc, [uint32]$pageIndex, [uint32]$destWidth) {
    $page = $pdfDoc.GetPage($pageIndex)
    $stream = New-Object Windows.Storage.Streams.InMemoryRandomAccessStream
    $options = New-Object Windows.Data.Pdf.PdfPageRenderOptions
    $ratio = $page.Size.Height / [double]$page.Size.Width
    $options.DestinationWidth = $destWidth
    $options.DestinationHeight = [uint32][Math]::Round($destWidth * $ratio)

    Await-WinRtAction ($page.RenderToStreamAsync($stream, $options))
    $stream.Seek(0) | Out-Null
    $netStream = [System.IO.WindowsRuntimeStreamExtensions]::AsStreamForRead($stream)
    $rawBitmap = New-Object System.Drawing.Bitmap($netStream)
    $clone = New-Object System.Drawing.Bitmap($rawBitmap.Width, $rawBitmap.Height, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($clone)
    $g.DrawImage($rawBitmap, 0, 0, $rawBitmap.Width, $rawBitmap.Height)
    $g.Dispose()
    $rawBitmap.Dispose()
    $netStream.Dispose()
    $stream.Dispose()
    $page.Dispose()
    return $clone
}

Add-Type -ReferencedAssemblies @("System.Drawing") -TypeDefinition @"
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

public static class UdesBitmapProcessor
{
    public static Bitmap CropNormalized(Bitmap src, double x1, double y1, double x2, double y2)
    {
        int sx = Math.Max(0, (int)Math.Floor(src.Width * x1));
        int sy = Math.Max(0, (int)Math.Floor(src.Height * y1));
        int ex = Math.Min(src.Width, (int)Math.Ceiling(src.Width * x2));
        int ey = Math.Min(src.Height, (int)Math.Ceiling(src.Height * y2));
        Rectangle rect = new Rectangle(sx, sy, Math.Max(1, ex - sx), Math.Max(1, ey - sy));
        Bitmap cropped = new Bitmap(rect.Width, rect.Height, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(cropped))
        {
            g.DrawImage(src, new Rectangle(0, 0, rect.Width, rect.Height), rect, GraphicsUnit.Pixel);
        }
        return cropped;
    }

    public static Bitmap RemoveWhiteBackgroundFloodFill(Bitmap bmp, int whiteThreshold)
    {
        int w = bmp.Width;
        int h = bmp.Height;
        Bitmap result = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(result))
        {
            g.DrawImage(bmp, 0, 0, w, h);
        }

        bool[,] visited = new bool[w, h];
        Queue<Point> queue = new Queue<Point>();

        for (int x = 0; x < w; x++)
        {
            TryEnqueueWhite(result, x, 0, whiteThreshold, visited, queue);
            TryEnqueueWhite(result, x, h - 1, whiteThreshold, visited, queue);
        }
        for (int y = 0; y < h; y++)
        {
            TryEnqueueWhite(result, 0, y, whiteThreshold, visited, queue);
            TryEnqueueWhite(result, w - 1, y, whiteThreshold, visited, queue);
        }

        int[] dx = { -1, 1, 0, 0 };
        int[] dy = { 0, 0, -1, 1 };

        while (queue.Count > 0)
        {
            Point p = queue.Dequeue();
            result.SetPixel(p.X, p.Y, Color.FromArgb(0, 255, 255, 255));

            for (int i = 0; i < 4; i++)
            {
                int nx = p.X + dx[i];
                int ny = p.Y + dy[i];
                if (nx >= 0 && nx < w && ny >= 0 && ny < h && !visited[nx, ny])
                {
                    Color c = result.GetPixel(nx, ny);
                    if (c.R >= whiteThreshold && c.G >= whiteThreshold && c.B >= whiteThreshold)
                    {
                        visited[nx, ny] = true;
                        queue.Enqueue(new Point(nx, ny));
                    }
                    else if (c.R >= 215 && c.G >= 215 && c.B >= 215)
                    {
                        int lum = (c.R + c.G + c.B) / 3;
                        int alpha = Math.Max(0, Math.Min(255, (255 - lum) * 4));
                        result.SetPixel(nx, ny, Color.FromArgb(alpha, c.R, c.G, c.B));
                    }
                }
            }
        }

        return TrimTransparentBounds(result, 8);
    }

    public static Bitmap RemoveBlueBackgroundKeepWhite(Bitmap bmp)
    {
        int w = bmp.Width;
        int h = bmp.Height;
        Bitmap result = new Bitmap(w, h, PixelFormat.Format32bppArgb);

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                Color c = bmp.GetPixel(x, y);
                // Fondo azul UDES (#014C97 -> R=1, G=76, B=151) hacia blanco puro (#FFFFFF)
                double t = (c.R - 2.0) / 253.0;
                if (t < 0.0) t = 0.0;
                if (t > 1.0) t = 1.0;
                int alpha = (int)Math.Round(t * 255.0);
                if (alpha < 6) alpha = 0;
                result.SetPixel(x, y, Color.FromArgb(alpha, 255, 255, 255));
            }
        }

        return TrimTransparentBounds(result, 8);
    }

    private static void TryEnqueueWhite(Bitmap bmp, int x, int y, int threshold, bool[,] visited, Queue<Point> queue)
    {
        if (visited[x, y]) return;
        Color c = bmp.GetPixel(x, y);
        if (c.R >= threshold && c.G >= threshold && c.B >= threshold)
        {
            visited[x, y] = true;
            queue.Enqueue(new Point(x, y));
        }
    }

    public static Bitmap TrimTransparentBounds(Bitmap src, int padding)
    {
        int minX = src.Width;
        int minY = src.Height;
        int maxX = -1;
        int maxY = -1;

        for (int y = 0; y < src.Height; y++)
        {
            for (int x = 0; x < src.Width; x++)
            {
                if (src.GetPixel(x, y).A > 8)
                {
                    if (x < minX) minX = x;
                    if (y < minY) minY = y;
                    if (x > maxX) maxX = x;
                    if (y > maxY) maxY = y;
                }
            }
        }

        if (maxX < minX || maxY < minY)
        {
            return src;
        }

        int sx = Math.Max(0, minX - padding);
        int sy = Math.Max(0, minY - padding);
        int w = Math.Min(src.Width - sx, (maxX - minX + 1) + padding * 2);
        int h = Math.Min(src.Height - sy, (maxY - minY + 1) + padding * 2);

        Bitmap trimmed = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(trimmed))
        {
            g.DrawImage(src, new Rectangle(0, 0, w, h), new Rectangle(sx, sy, w, h), GraphicsUnit.Pixel);
        }
        src.Dispose();
        return trimmed;
    }

    public static void SaveMultiResIcon(Bitmap shieldSource, string icoOutputPath)
    {
        int[] sizes = new[] { 32, 64, 128 };
        List<byte[]> pngFrames = new List<byte[]>(sizes.Length);

        Color udesBlue = Color.FromArgb(255, 1, 76, 151);    // #014C97
        Color udesGold = Color.FromArgb(255, 206, 162, 132); // #CEA284

        foreach (int size in sizes)
        {
            using (Bitmap frame = new Bitmap(size, size, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(frame))
                {
                    g.SmoothingMode = SmoothingMode.HighQuality;
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.Clear(udesBlue);

                    float borderWidth = Math.Max(2.0f, size / 16.0f);
                    float half = borderWidth / 2.0f;
                    using (Pen goldPen = new Pen(udesGold, borderWidth))
                    {
                        g.DrawRectangle(goldPen, half, half, size - borderWidth, size - borderWidth);
                    }

                    if (shieldSource != null)
                    {
                        float pad = Math.Max(3.0f, size * 0.12f);
                        float availW = size - pad * 2.0f;
                        float availH = size - pad * 2.0f;
                        float scale = Math.Min(availW / shieldSource.Width, availH / shieldSource.Height);
                        float drawW = shieldSource.Width * scale;
                        float drawH = shieldSource.Height * scale;
                        float drawX = (size - drawW) / 2.0f;
                        float drawY = (size - drawH) / 2.0f;
                        g.DrawImage(shieldSource, drawX, drawY, drawW, drawH);
                    }
                }

                using (MemoryStream ms = new MemoryStream())
                {
                    frame.Save(ms, ImageFormat.Png);
                    pngFrames.Add(ms.ToArray());
                }
            }
        }

        string dir = Path.GetDirectoryName(icoOutputPath);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
        {
            Directory.CreateDirectory(dir);
        }

        using (FileStream fs = new FileStream(icoOutputPath, FileMode.Create, FileAccess.Write))
        using (BinaryWriter bw = new BinaryWriter(fs))
        {
            bw.Write((ushort)0); // Reserved
            bw.Write((ushort)1); // Type: ICO
            bw.Write((ushort)sizes.Length);

            int offset = 6 + (16 * sizes.Length);
            for (int i = 0; i < sizes.Length; i++)
            {
                int size = sizes[i];
                byte[] data = pngFrames[i];

                bw.Write((byte)(size >= 256 ? 0 : size));
                bw.Write((byte)(size >= 256 ? 0 : size));
                bw.Write((byte)0);  // ColorCount
                bw.Write((byte)0);  // Reserved
                bw.Write((ushort)1); // Planes
                bw.Write((ushort)32); // BitCount
                bw.Write((uint)data.Length);
                bw.Write((uint)offset);
                offset += data.Length;
            }

            foreach (byte[] data in pngFrames)
            {
                bw.Write(data);
            }
        }
    }
}
"@

$fullPdfPath = [System.IO.Path]::GetFullPath($PdfPath)
$storageFile = Await-WinRtOperation ([Windows.Storage.StorageFile]::GetFileFromPathAsync($fullPdfPath)) ([Windows.Storage.StorageFile])
$pdfDoc = Await-WinRtOperation ([Windows.Data.Pdf.PdfDocument]::LoadFromFileAsync($storageFile)) ([Windows.Data.Pdf.PdfDocument])

try {
    # 1. Logo Blanco Horizontal (Pagina 1, indice 0)
    $page1 = Render-PdfPageBitmap $pdfDoc 0 5760
    $cropWhite = [UdesBitmapProcessor]::CropNormalized($page1, 0.718, 0.625, 0.915, 0.768)
    $logoWhite = [UdesBitmapProcessor]::RemoveBlueBackgroundKeepWhite($cropWhite)
    $logoWhitePath = Join-Path $OutputDir "logo_udes_blanco.png"
    $logoWhite.Save($logoWhitePath, [System.Drawing.Imaging.ImageFormat]::Png)
    $logoWhite.Dispose()
    $cropWhite.Dispose()
    $page1.Dispose()

    # 2. Escudo Oficial UDES (Pagina 2, indice 1) y Generacion de app_icon.ico
    $page2 = Render-PdfPageBitmap $pdfDoc 1 3840
    $cropEscudo = [UdesBitmapProcessor]::CropNormalized($page2, 0.648, 0.190, 0.778, 0.410)
    $escudo = [UdesBitmapProcessor]::RemoveWhiteBackgroundFloodFill($cropEscudo, 238)
    $escudoPath = Join-Path $OutputDir "escudo_udes.png"
    $escudo.Save($escudoPath, [System.Drawing.Imaging.ImageFormat]::Png)
    $icoPath = Join-Path $OutputDir "app_icon.ico"
    [UdesBitmapProcessor]::SaveMultiResIcon($escudo, $icoPath)
    $escudo.Dispose()
    $cropEscudo.Dispose()
    $page2.Dispose()

    # 3. Logo Color Horizontal con inscripcion legal (Pagina 4, indice 3)
    $page4 = Render-PdfPageBitmap $pdfDoc 3 5760
    $cropColor = [UdesBitmapProcessor]::CropNormalized($page4, 0.225, 0.372, 0.468, 0.538)
    $logoColor = [UdesBitmapProcessor]::RemoveWhiteBackgroundFloodFill($cropColor, 238)
    $logoColorPath = Join-Path $OutputDir "logo_udes_color.png"
    $logoColor.Save($logoColorPath, [System.Drawing.Imaging.ImageFormat]::Png)
    $logoColor.Dispose()
    $cropColor.Dispose()
    $page4.Dispose()

    if (-not [string]::IsNullOrWhiteSpace($AppOutputDir)) {
        if (-not (Test-Path -LiteralPath $AppOutputDir)) {
            New-Item -ItemType Directory -Path $AppOutputDir -Force | Out-Null
        }
        Copy-Item -LiteralPath $escudoPath -Destination (Join-Path $AppOutputDir "logo_udes.png") -Force
        $appAssetsDir = Join-Path $AppOutputDir "Assets"
        if (-not (Test-Path -LiteralPath $appAssetsDir)) {
            New-Item -ItemType Directory -Path $appAssetsDir -Force | Out-Null
        }
        Copy-Item -LiteralPath $logoColorPath -Destination (Join-Path $appAssetsDir "logo_udes_color.png") -Force
        Copy-Item -LiteralPath $logoWhitePath -Destination (Join-Path $appAssetsDir "logo_udes_blanco.png") -Force
        Copy-Item -LiteralPath $escudoPath -Destination (Join-Path $appAssetsDir "escudo_udes.png") -Force
        Copy-Item -LiteralPath $icoPath -Destination (Join-Path $appAssetsDir "app_icon.ico") -Force
    }
}
finally {
    if ($pdfDoc -is [System.IDisposable]) {
        $pdfDoc.Dispose()
    }
}
