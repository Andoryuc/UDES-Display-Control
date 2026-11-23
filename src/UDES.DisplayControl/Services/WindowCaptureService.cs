using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using UDES.DisplayControl.Models;

namespace UDES.DisplayControl.Services;

public sealed class InstalledAppOption
{
    public string DisplayName { get; init; } = string.Empty;
    public string ProcessName { get; init; } = string.Empty;
    public string ExecutablePath { get; init; } = string.Empty;
    public bool IsCustomOption { get; init; }
}

public sealed class ExternalWindowInfo
{
    public IntPtr Handle { get; init; }
    public string ProcessName { get; init; } = string.Empty;
    public string WindowTitle { get; init; } = string.Empty;
    public int Width { get; init; }
    public int Height { get; init; }
    public string DimensionsText => $"{Width} x {Height} px";
}

public sealed class ActiveCaptureInfo
{
    public bool IsExternalCaptureActive { get; init; }
    public IntPtr Handle { get; init; }
    public int ProcessId { get; init; }
    public string ProcessName { get; init; } = string.Empty;
    public string ExecutablePath { get; init; } = string.Empty;
    public string WindowTitle { get; init; } = string.Empty;
    public string CleanWindowTitle { get; init; } = string.Empty;
    public string TargetUrl { get; init; } = string.Empty;
}

public static class WindowCaptureService
{
    private const uint PW_RENDERFULLCONTENT = 0x00000002;
    private const int SRCCOPY = 0x00CC0020;
    private const int SW_RESTORE = 9;
    private const int DWMWA_EXTENDED_FRAME_BOUNDS = 9;
    private const int DWMWA_CLOAKED = 14;
    private const int HORZRES = 8;
    private const int VERTRES = 10;
    private const int DESKTOPVERTRES = 117;
    private const int DESKTOPHORZRES = 118;
    private const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;
    private static readonly IntPtr HWND_TOP = new IntPtr(0);
    private static readonly IntPtr HWND_BOTTOM = new IntPtr(1);
    private const uint SWP_NOSIZE = 0x0001;
    private const uint SWP_NOACTIVATE = 0x0010;
    private const uint SWP_SHOWWINDOW = 0x0040;

    private static IntPtr _activeCaptureHwnd = IntPtr.Zero;
    private static string _activeCaptureProcess = string.Empty;
    private static string _activeCaptureTitle = string.Empty;
    private static readonly object _hiddenLock = new();
    private static readonly Dictionary<IntPtr, RECT> _hiddenWindowOriginalRects = new();
    [ThreadStatic]
    private static byte[]? _sampleRowBuffer;

    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential)]
    public struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool IsWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool IsIconic(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

    [DllImport("user32.dll")]
    private static extern int GetWindowTextLength(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

    [DllImport("user32.dll")]
    private static extern bool GetClientRect(IntPtr hWnd, out RECT lpRect);

    [DllImport("user32.dll")]
    private static extern IntPtr GetDC(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern IntPtr GetWindowDC(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

    [DllImport("user32.dll")]
    private static extern bool PrintWindow(IntPtr hwnd, IntPtr hdcBlt, uint nFlags);

    [DllImport("gdi32.dll")]
    private static extern IntPtr CreateCompatibleDC(IntPtr hdc);

    [DllImport("gdi32.dll")]
    private static extern IntPtr CreateCompatibleBitmap(IntPtr hdc, int nWidth, int nHeight);

    [DllImport("gdi32.dll")]
    private static extern IntPtr SelectObject(IntPtr hdc, IntPtr hgdiobj);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr hObject);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteDC(IntPtr hdc);

    [DllImport("gdi32.dll")]
    private static extern int GetDeviceCaps(IntPtr hdc, int nIndex);

    [DllImport("gdi32.dll")]
    private static extern bool BitBlt(
        IntPtr hdcDest,
        int nXDest,
        int nYDest,
        int nWidth,
        int nHeight,
        IntPtr hdcSrc,
        int nXSrc,
        int nYSrc,
        int dwRop);

    [DllImport("dwmapi.dll")]
    private static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out int pvAttribute, int cbAttribute);

    [DllImport("dwmapi.dll")]
    private static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out RECT pvAttribute, int cbAttribute);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr OpenProcess(uint dwDesiredAccess, bool bInheritHandle, uint dwProcessId);

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool QueryFullProcessImageName(IntPtr hProcess, uint dwFlags, StringBuilder lpExeName, ref int lpdwSize);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool CloseHandle(IntPtr hObject);

    public static void SetActiveCapture(IntPtr hwnd, string processName, string windowTitle)
    {
        _activeCaptureHwnd = hwnd;
        _activeCaptureProcess = processName ?? string.Empty;
        _activeCaptureTitle = windowTitle ?? string.Empty;
    }

    public static void ClearActiveCapture()
    {
        _activeCaptureHwnd = IntPtr.Zero;
        _activeCaptureProcess = string.Empty;
        _activeCaptureTitle = string.Empty;
    }

    public static List<ExternalWindowInfo> GetOpenWindows()
    {
        var results = new List<ExternalWindowInfo>();
        int currentPid = Environment.ProcessId;

        EnumWindows((hWnd, _) =>
        {
            if (!IsWindowVisible(hWnd) || IsWindowCloaked(hWnd))
            {
                return true;
            }

            int titleLen = GetWindowTextLength(hWnd);
            if (titleLen <= 0)
            {
                return true;
            }

            if (!GetExtendedFrameBounds(hWnd, out RECT rect))
            {
                return true;
            }

            int width = rect.Right - rect.Left;
            int height = rect.Bottom - rect.Top;
            if (width < 80 || height < 60)
            {
                return true;
            }

            string title = ReadWindowTitle(hWnd);
            if (string.IsNullOrWhiteSpace(title) ||
                string.Equals(title, "Program Manager", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(title, "Windows Input Experience", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            GetWindowThreadProcessId(hWnd, out uint pid);
            if (pid == 0 || pid == currentPid)
            {
                return true;
            }

            string procName = "Aplicación";
            try
            {
                using var proc = Process.GetProcessById((int)pid);
                procName = proc.ProcessName;
            }
            catch
            {
                // Ignorar si el proceso terminó durante la enumeración
            }

            results.Add(new ExternalWindowInfo
            {
                Handle = hWnd,
                ProcessName = procName,
                WindowTitle = title,
                Width = width,
                Height = height
            });

            return true;
        }, IntPtr.Zero);

        return results
            .OrderBy(w => w.ProcessName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(w => w.WindowTitle, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public static bool IsHandleValid(IntPtr hwnd)
    {
        return hwnd != IntPtr.Zero && IsWindow(hwnd);
    }

    public static void RestoreIfMinimized(IntPtr hwnd)
    {
        if (IsHandleValid(hwnd) && IsIconic(hwnd))
        {
            ShowWindow(hwnd, SW_RESTORE);
        }
    }

    public static void FocusWindow(IntPtr hwnd)
    {
        if (!IsHandleValid(hwnd))
        {
            return;
        }

        RestoreIfMinimized(hwnd);
        SetForegroundWindow(hwnd);
    }

    public static bool IsWindowMinimized(IntPtr hwnd)
    {
        return IsHandleValid(hwnd) && IsIconic(hwnd);
    }

    public static bool IsWindowHiddenOffScreen(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero)
        {
            return false;
        }

        lock (_hiddenLock)
        {
            return _hiddenWindowOriginalRects.ContainsKey(hwnd);
        }
    }

    public static bool HideWindowOffScreen(IntPtr hwnd)
    {
        if (!IsHandleValid(hwnd))
        {
            return false;
        }

        lock (_hiddenLock)
        {
            if (_hiddenWindowOriginalRects.ContainsKey(hwnd))
            {
                return true;
            }
        }

        if (IsIconic(hwnd))
        {
            ShowWindow(hwnd, SW_RESTORE);
        }

        if (!GetWindowRect(hwnd, out RECT origRect))
        {
            return false;
        }

        if (origRect.Left <= -20000 || origRect.Top <= -20000)
        {
            return false;
        }

        int width = Math.Max(100, origRect.Right - origRect.Left);
        int height = Math.Max(100, origRect.Bottom - origRect.Top);

        lock (_hiddenLock)
        {
            _hiddenWindowOriginalRects[hwnd] = origRect;
        }

        bool moved = SetWindowPos(hwnd, HWND_BOTTOM, -32000, -32000, width, height, SWP_NOACTIVATE | SWP_NOSIZE);
        if (!moved)
        {
            lock (_hiddenLock)
            {
                _hiddenWindowOriginalRects.Remove(hwnd);
            }
        }

        return moved;
    }

    public static bool RestoreHiddenWindow(IntPtr hwnd)
    {
        RECT origRect;
        lock (_hiddenLock)
        {
            if (!_hiddenWindowOriginalRects.TryGetValue(hwnd, out origRect))
            {
                return false;
            }

            _hiddenWindowOriginalRects.Remove(hwnd);
        }

        if (!IsHandleValid(hwnd))
        {
            return false;
        }

        int width = Math.Max(100, origRect.Right - origRect.Left);
        int height = Math.Max(100, origRect.Bottom - origRect.Top);
        ShowWindow(hwnd, SW_RESTORE);
        bool restored = SetWindowPos(hwnd, HWND_TOP, origRect.Left, origRect.Top, width, height, SWP_SHOWWINDOW);
        SetForegroundWindow(hwnd);
        return restored;
    }

    public static void RestoreAllHiddenWindows()
    {
        List<IntPtr> handles;
        lock (_hiddenLock)
        {
            handles = _hiddenWindowOriginalRects.Keys.ToList();
        }

        foreach (IntPtr hwnd in handles)
        {
            RestoreHiddenWindow(hwnd);
        }
    }

    /// <summary>
    /// Conserva el tamaño y posición actual de la ventana capturada; únicamente restaura si está minimizada al iniciar captura.
    /// </summary>
    public static void PositionWindowOutsideLedArea(
        IntPtr hwnd,
        int ledLeft = 0,
        int ledTop = 250,
        int ledWidth = 321,
        int ledHeight = 241)
    {
        RestoreIfMinimized(hwnd);
    }

    public static bool GetExtendedFrameBounds(IntPtr hwnd, out RECT rect)
    {
        try
        {
            int hr = DwmGetWindowAttribute(hwnd, DWMWA_EXTENDED_FRAME_BOUNDS, out rect, Marshal.SizeOf<RECT>());
            if (hr == 0 && rect.Right > rect.Left && rect.Bottom > rect.Top)
            {
                return true;
            }
        }
        catch
        {
            // Continuar con GetWindowRect como respaldo
        }

        return GetWindowRect(hwnd, out rect);
    }

    public static BitmapSource? CaptureWindow(
        IntPtr hwnd,
        bool isDisplayWindowVisible = false,
        int ledLeft = 0,
        int ledTop = 250,
        int ledWidth = 321,
        int ledHeight = 241)
    {
        if (!IsHandleValid(hwnd) || IsIconic(hwnd))
        {
            return null;
        }

        var printFrame = CaptureViaPrintWindow(hwnd);
        if (IsWindowHiddenOffScreen(hwnd))
        {
            return printFrame;
        }

        if (printFrame != null && !IsBitmapCompletelyBlack(printFrame))
        {
            return printFrame;
        }

        return CaptureScreenRegionBitBlt(hwnd) ?? printFrame;
    }

    private static (double DpiX, double DpiY) GetMainWindowDpiScale()
    {
        try
        {
            var mainWindow = Application.Current?.MainWindow;
            if (mainWindow != null)
            {
                DpiScale dpi = VisualTreeHelper.GetDpi(mainWindow);
                if (dpi.DpiScaleX > 0 && dpi.DpiScaleY > 0)
                {
                    return (dpi.DpiScaleX, dpi.DpiScaleY);
                }
            }
        }
        catch
        {
            // Ignorar si MainWindow no está disponible o se consulta fuera del hilo UI
        }

        return (1.0, 1.0);
    }

    private static bool IsBitmapCompletelyBlack(BitmapSource bitmap)
    {
        int width = bitmap.PixelWidth;
        int height = bitmap.PixelHeight;
        if (width <= 0 || height <= 0)
        {
            return true;
        }

        try
        {
            BitmapSource source = bitmap;
            if (source.Format != PixelFormats.Bgr32 &&
                source.Format != PixelFormats.Bgra32 &&
                source.Format != PixelFormats.Pbgra32 &&
                source.Format != PixelFormats.Bgr24)
            {
                var converted = new FormatConvertedBitmap();
                converted.BeginInit();
                converted.Source = bitmap;
                converted.DestinationFormat = PixelFormats.Bgra32;
                converted.EndInit();
                source = converted;
            }

            int bpp = (source.Format.BitsPerPixel + 7) / 8;
            if (bpp < 3)
            {
                return false;
            }

            int stride = width * bpp;
            if (_sampleRowBuffer == null || _sampleRowBuffer.Length < stride)
            {
                _sampleRowBuffer = new byte[stride];
            }
            byte[] rowBuffer = _sampleRowBuffer;

            const int rowSamples = 8;
            const int colSamples = 12;
            int stepX = Math.Max(1, width / colSamples);

            for (int r = 0; r < rowSamples; r++)
            {
                int y = Math.Clamp((int)((r + 0.5) * height / rowSamples), 0, height - 1);
                source.CopyPixels(new Int32Rect(0, y, width, 1), rowBuffer, stride, 0);

                for (int x = 0; x < width; x += stepX)
                {
                    int idx = x * bpp;
                    if (idx + 2 < rowBuffer.Length)
                    {
                        byte b = rowBuffer[idx];
                        byte g = rowBuffer[idx + 1];
                        byte red = rowBuffer[idx + 2];
                        if (red != 0 || g != 0 || b != 0)
                        {
                            return false;
                        }
                    }
                }
            }

            return true;
        }
        catch
        {
            return false;
        }
    }

    private static BitmapSource? CaptureScreenRegionBitBlt(IntPtr hwnd)
    {
        if (!GetExtendedFrameBounds(hwnd, out RECT region))
        {
            return null;
        }

        (double dpiX, double dpiY) = GetMainWindowDpiScale();

        IntPtr hdcScreen = IntPtr.Zero;
        IntPtr hdcMem = IntPtr.Zero;
        IntPtr hBitmap = IntPtr.Zero;
        IntPtr hOld = IntPtr.Zero;

        try
        {
            hdcScreen = GetDC(IntPtr.Zero);
            if (hdcScreen == IntPtr.Zero)
            {
                return null;
            }

            int screenHorzRes = GetDeviceCaps(hdcScreen, HORZRES);
            int screenDesktopHorzRes = GetDeviceCaps(hdcScreen, DESKTOPHORZRES);
            int screenVertRes = GetDeviceCaps(hdcScreen, VERTRES);
            int screenDesktopVertRes = GetDeviceCaps(hdcScreen, DESKTOPVERTRES);

            double coordScaleX = (screenHorzRes > 0 && screenDesktopHorzRes > screenHorzRes)
                ? dpiX
                : 1.0;
            double coordScaleY = (screenVertRes > 0 && screenDesktopVertRes > screenVertRes)
                ? dpiY
                : 1.0;

            int left = (int)Math.Round(region.Left * coordScaleX);
            int top = (int)Math.Round(region.Top * coordScaleY);
            int right = (int)Math.Round(region.Right * coordScaleX);
            int bottom = (int)Math.Round(region.Bottom * coordScaleY);

            int width = right - left;
            int height = bottom - top;
            if (width <= 0 || height <= 0)
            {
                return null;
            }

            hdcMem = CreateCompatibleDC(hdcScreen);
            if (hdcMem == IntPtr.Zero)
            {
                return null;
            }

            hBitmap = CreateCompatibleBitmap(hdcScreen, width, height);
            if (hBitmap == IntPtr.Zero)
            {
                return null;
            }

            hOld = SelectObject(hdcMem, hBitmap);
            if (!BitBlt(hdcMem, 0, 0, width, height, hdcScreen, left, top, SRCCOPY))
            {
                return null;
            }

            var bitmapSource = Imaging.CreateBitmapSourceFromHBitmap(
                hBitmap,
                IntPtr.Zero,
                Int32Rect.Empty,
                BitmapSizeOptions.FromEmptyOptions());
            bitmapSource.Freeze();
            return bitmapSource;
        }
        catch
        {
            return null;
        }
        finally
        {
            if (hOld != IntPtr.Zero && hdcMem != IntPtr.Zero)
            {
                SelectObject(hdcMem, hOld);
            }
            if (hBitmap != IntPtr.Zero)
            {
                DeleteObject(hBitmap);
            }
            if (hdcMem != IntPtr.Zero)
            {
                DeleteDC(hdcMem);
            }
            if (hdcScreen != IntPtr.Zero)
            {
                ReleaseDC(IntPtr.Zero, hdcScreen);
            }
        }
    }

    private static BitmapSource? CaptureViaPrintWindow(IntPtr hwnd)
    {
        int width = 0;
        int height = 0;

        if (GetWindowRect(hwnd, out RECT winRect))
        {
            width = winRect.Right - winRect.Left;
            height = winRect.Bottom - winRect.Top;
        }

        if (width <= 0 || height <= 0)
        {
            if (GetClientRect(hwnd, out RECT clientRect))
            {
                width = clientRect.Right - clientRect.Left;
                height = clientRect.Bottom - clientRect.Top;
            }
        }

        if (width <= 0 || height <= 0)
        {
            return null;
        }

        IntPtr hdcWindow = IntPtr.Zero;
        IntPtr hdcMem = IntPtr.Zero;
        IntPtr hBitmap = IntPtr.Zero;
        IntPtr hOld = IntPtr.Zero;

        try
        {
            hdcWindow = GetWindowDC(hwnd);
            if (hdcWindow == IntPtr.Zero)
            {
                hdcWindow = GetDC(hwnd);
            }

            if (hdcWindow == IntPtr.Zero)
            {
                return null;
            }

            hdcMem = CreateCompatibleDC(hdcWindow);
            if (hdcMem == IntPtr.Zero)
            {
                return null;
            }

            hBitmap = CreateCompatibleBitmap(hdcWindow, width, height);
            if (hBitmap == IntPtr.Zero)
            {
                return null;
            }

            hOld = SelectObject(hdcMem, hBitmap);

            bool captured = PrintWindow(hwnd, hdcMem, PW_RENDERFULLCONTENT);
            if (!captured)
            {
                captured = PrintWindow(hwnd, hdcMem, 0);
            }

            if (!captured)
            {
                return null;
            }

            var bitmapSource = Imaging.CreateBitmapSourceFromHBitmap(
                hBitmap,
                IntPtr.Zero,
                Int32Rect.Empty,
                BitmapSizeOptions.FromEmptyOptions());
            bitmapSource.Freeze();
            return bitmapSource;
        }
        catch
        {
            return null;
        }
        finally
        {
            if (hOld != IntPtr.Zero && hdcMem != IntPtr.Zero)
            {
                SelectObject(hdcMem, hOld);
            }
            if (hBitmap != IntPtr.Zero)
            {
                DeleteObject(hBitmap);
            }
            if (hdcMem != IntPtr.Zero)
            {
                DeleteDC(hdcMem);
            }
            if (hdcWindow != IntPtr.Zero)
            {
                ReleaseDC(hwnd, hdcWindow);
            }
        }
    }

    public static ActiveCaptureInfo GetActiveCaptureInfo(IntPtr hwndOverride = default)
    {
        IntPtr targetHwnd = hwndOverride != IntPtr.Zero ? hwndOverride : _activeCaptureHwnd;
        if (!IsHandleValid(targetHwnd))
        {
            return new ActiveCaptureInfo { IsExternalCaptureActive = false };
        }

        GetWindowThreadProcessId(targetHwnd, out uint pid);
        string procName = _activeCaptureProcess;
        string exePath = string.Empty;

        if (pid != 0)
        {
            try
            {
                using var proc = Process.GetProcessById((int)pid);
                if (string.IsNullOrWhiteSpace(procName))
                {
                    procName = proc.ProcessName;
                }

                exePath = proc.MainModule?.FileName ?? string.Empty;
            }
            catch
            {
                // Usar respaldo Win32 si MainModule no es accesible directamente
            }

            if (string.IsNullOrWhiteSpace(exePath))
            {
                exePath = QueryProcessExecutablePath(pid);
            }
        }

        string liveTitle = ReadWindowTitle(targetHwnd);
        if (string.IsNullOrWhiteSpace(liveTitle))
        {
            liveTitle = _activeCaptureTitle;
        }

        string cleanTitle = CleanBrowserWindowTitle(liveTitle);
        string detectedUrl = TryExtractBrowserUrl(targetHwnd, procName);

        return new ActiveCaptureInfo
        {
            IsExternalCaptureActive = true,
            Handle = targetHwnd,
            ProcessId = (int)pid,
            ProcessName = procName,
            ExecutablePath = exePath,
            WindowTitle = liveTitle,
            CleanWindowTitle = cleanTitle,
            TargetUrl = detectedUrl
        };
    }

    private static string QueryProcessExecutablePath(uint pid)
    {
        IntPtr hProc = IntPtr.Zero;
        try
        {
            hProc = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
            if (hProc == IntPtr.Zero)
            {
                return string.Empty;
            }

            var sb = new StringBuilder(1024);
            int size = sb.Capacity;
            if (QueryFullProcessImageName(hProc, 0, sb, ref size))
            {
                return sb.ToString();
            }
        }
        catch
        {
            // Ignorar si no es posible consultar la ruta del proceso
        }
        finally
        {
            if (hProc != IntPtr.Zero)
            {
                CloseHandle(hProc);
            }
        }

        return string.Empty;
    }

    private static string CleanBrowserWindowTitle(string title)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            return string.Empty;
        }

        string[] suffixes =
        {
            " - Google Chrome",
            " - Brave",
            " - Opera",
            " - Microsoft Edge",
            " - Microsoft\u200B Edge",
            " — Mozilla Firefox",
            " - Mozilla Firefox"
        };

        string cleaned = title.Trim();
        foreach (string suffix in suffixes)
        {
            if (cleaned.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
            {
                cleaned = cleaned[..^suffix.Length].Trim();
                break;
            }
        }

        return cleaned;
    }

    private static string TryExtractBrowserUrl(IntPtr hwnd, string processName)
    {
        try
        {
            if (!IsBrowserProcess(processName))
            {
                return string.Empty;
            }

            var root = AutomationElement.FromHandle(hwnd);
            if (root == null)
            {
                return string.Empty;
            }

            var editCondition = new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Edit);
            var edits = root.FindAll(TreeScope.Descendants, editCondition);
            if (edits == null || edits.Count == 0)
            {
                return string.Empty;
            }

            string fallbackCandidate = string.Empty;
            foreach (AutomationElement edit in edits)
            {
                try
                {
                    if (!edit.TryGetCurrentPattern(ValuePattern.Pattern, out var patternObj) ||
                        patternObj is not ValuePattern valuePattern)
                    {
                        continue;
                    }

                    string rawValue = (valuePattern.Current.Value ?? string.Empty).Trim();
                    if (string.IsNullOrWhiteSpace(rawValue))
                    {
                        continue;
                    }

                    string autoId = edit.Current.AutomationId ?? string.Empty;
                    string name = edit.Current.Name ?? string.Empty;

                    bool isKnownAddressBar =
                        string.Equals(autoId, "urlbar-input", StringComparison.OrdinalIgnoreCase) ||
                        name.Contains("Address", StringComparison.OrdinalIgnoreCase) ||
                        name.Contains("direcciones", StringComparison.OrdinalIgnoreCase) ||
                        name.Contains("Search or enter", StringComparison.OrdinalIgnoreCase) ||
                        name.Contains("Busca o escribe", StringComparison.OrdinalIgnoreCase) ||
                        name.Contains("URL", StringComparison.OrdinalIgnoreCase);

                    if (isKnownAddressBar)
                    {
                        return NormalizeDetectedUrl(rawValue);
                    }

                    if (string.IsNullOrWhiteSpace(fallbackCandidate) && LooksLikeUrl(rawValue))
                    {
                        fallbackCandidate = NormalizeDetectedUrl(rawValue);
                    }
                }
                catch
                {
                    // Continuar con el siguiente elemento de automatización
                }
            }

            return fallbackCandidate;
        }
        catch
        {
            return string.Empty;
        }
    }

    private static bool IsBrowserProcess(string processName)
    {
        if (string.IsNullOrWhiteSpace(processName))
        {
            return false;
        }

        return processName.Equals("chrome", StringComparison.OrdinalIgnoreCase) ||
               processName.Equals("msedge", StringComparison.OrdinalIgnoreCase) ||
               processName.Equals("brave", StringComparison.OrdinalIgnoreCase) ||
               processName.Equals("opera", StringComparison.OrdinalIgnoreCase) ||
               processName.Equals("firefox", StringComparison.OrdinalIgnoreCase) ||
               processName.Equals("vivaldi", StringComparison.OrdinalIgnoreCase);
    }

    private static bool LooksLikeUrl(string text)
    {
        if (string.IsNullOrWhiteSpace(text) || text.Contains(' '))
        {
            return false;
        }

        return text.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
               text.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
               text.StartsWith("localhost", StringComparison.OrdinalIgnoreCase) ||
               text.Contains('.');
    }

    private static string NormalizeDetectedUrl(string raw)
    {
        string trimmed = raw.Trim();
        if (string.IsNullOrWhiteSpace(trimmed))
        {
            return string.Empty;
        }

        if (trimmed.Contains("://", StringComparison.Ordinal))
        {
            return trimmed;
        }

        if (LooksLikeUrl(trimmed))
        {
            return "https://" + trimmed;
        }

        return trimmed;
    }

    public static List<InstalledAppOption> DetectRegisteredAppPaths()
    {
        var found = new Dictionary<string, InstalledAppOption>(StringComparer.OrdinalIgnoreCase);

        try
        {
            foreach (var root in new[] { Registry.LocalMachine, Registry.CurrentUser })
            {
                using var baseKey = root.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths");
                if (baseKey == null)
                {
                    continue;
                }

                foreach (string subKeyName in baseKey.GetSubKeyNames())
                {
                    using var subKey = baseKey.OpenSubKey(subKeyName);
                    if (subKey?.GetValue(null) is not string rawPath || string.IsNullOrWhiteSpace(rawPath))
                    {
                        continue;
                    }

                    string cleanedPath = rawPath.Trim().Trim('"');
                    if (!File.Exists(cleanedPath) || !cleanedPath.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    string procName = Path.GetFileNameWithoutExtension(cleanedPath);
                    if (!found.ContainsKey(cleanedPath))
                    {
                        found[cleanedPath] = new InstalledAppOption
                        {
                            DisplayName = procName,
                            ProcessName = procName,
                            ExecutablePath = cleanedPath,
                            IsCustomOption = false
                        };
                    }
                }
            }
        }
        catch
        {
            // Ignorar errores de acceso al registro
        }

        return found.Values
            .OrderBy(x => x.DisplayName, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public static ExternalWindowInfo? FindWindowByProcess(string processName, string? titleHint = null)
    {
        if (string.IsNullOrWhiteSpace(processName))
        {
            return null;
        }

        var windows = GetOpenWindows()
            .Where(w => string.Equals(w.ProcessName, processName, StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (windows.Count == 0)
        {
            return null;
        }

        if (!string.IsNullOrWhiteSpace(titleHint))
        {
            var titleMatch = windows.FirstOrDefault(w =>
                w.WindowTitle.Contains(titleHint, StringComparison.OrdinalIgnoreCase));
            if (titleMatch != null)
            {
                return titleMatch;
            }
        }

        return windows[0];
    }

    public static bool LaunchProcess(string processName)
    {
        if (string.IsNullOrWhiteSpace(processName))
        {
            return false;
        }

        try
        {
            string exeName = processName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
                ? processName
                : processName + ".exe";

            Process.Start(new ProcessStartInfo
            {
                FileName = exeName,
                UseShellExecute = true
            });
            return true;
        }
        catch
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = processName,
                    UseShellExecute = true
                });
                return true;
            }
            catch
            {
                return false;
            }
        }
    }

    private static string ReadWindowTitle(IntPtr hWnd)
    {
        int titleLen = GetWindowTextLength(hWnd);
        if (titleLen <= 0)
        {
            return string.Empty;
        }

        var sb = new StringBuilder(titleLen + 1);
        GetWindowText(hWnd, sb, sb.Capacity);
        return sb.ToString().Trim();
    }

    private static bool IsWindowCloaked(IntPtr hwnd)
    {
        try
        {
            int cloaked = 0;
            int hr = DwmGetWindowAttribute(hwnd, DWMWA_CLOAKED, out cloaked, Marshal.SizeOf<int>());
            return hr == 0 && cloaked != 0;
        }
        catch
        {
            return false;
        }
    }

    public static string ResolveProcessNameForShortcut(SavedShortcut shortcut)
    {
        if (!string.IsNullOrWhiteSpace(shortcut.ExecutablePath))
        {
            return Path.GetFileNameWithoutExtension(shortcut.ExecutablePath);
        }

        return shortcut.BrowserOrApp switch
        {
            "Google Chrome" => "chrome",
            "Brave" => "brave",
            "Opera" => "opera",
            "Microsoft Edge" => "msedge",
            "Mozilla Firefox" => "firefox",
            _ => Path.GetFileNameWithoutExtension(shortcut.BrowserOrApp)
        };
    }

    public static ExternalWindowInfo? FindWindowForShortcut(SavedShortcut shortcut)
    {
        string expectedProcess = ResolveProcessNameForShortcut(shortcut);
        if (string.IsNullOrWhiteSpace(expectedProcess))
        {
            return null;
        }

        var processWindows = GetOpenWindows()
            .Where(w => string.Equals(w.ProcessName, expectedProcess, StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (processWindows.Count == 0)
        {
            return null;
        }

        if (!string.IsNullOrWhiteSpace(shortcut.DisplayName))
        {
            var byDisplayName = processWindows.FirstOrDefault(w =>
                w.WindowTitle.Contains(shortcut.DisplayName, StringComparison.OrdinalIgnoreCase));
            if (byDisplayName != null)
            {
                return byDisplayName;
            }
        }

        if (!string.IsNullOrWhiteSpace(shortcut.TargetUrl))
        {
            string? hostToken = ExtractUrlMatchToken(shortcut.TargetUrl);
            if (!string.IsNullOrWhiteSpace(hostToken))
            {
                var byUrlToken = processWindows.FirstOrDefault(w =>
                    w.WindowTitle.Contains(hostToken, StringComparison.OrdinalIgnoreCase));
                if (byUrlToken != null)
                {
                    return byUrlToken;
                }
            }

            return null;
        }

        return processWindows[0];
    }

    private static string? ExtractUrlMatchToken(string url)
    {
        try
        {
            string normalized = url.Contains("://", StringComparison.Ordinal) ? url : "https://" + url;
            if (Uri.TryCreate(normalized, UriKind.Absolute, out var uri))
            {
                string host = uri.Host.Replace("www.", string.Empty, StringComparison.OrdinalIgnoreCase);
                int dotIdx = host.IndexOf('.');
                return dotIdx > 0 ? host[..dotIdx] : host;
            }
        }
        catch
        {
            // Ignorar URL inválida
        }

        return null;
    }
}
