using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using UDES.DisplayControl.Models;
using UDES.DisplayControl.Services;

namespace UDES.DisplayControl.Views;

public record PlaybackTelemetry(
    bool IsPaused,
    bool IsLiveCapturing,
    string LiveCaptureProcess,
    MediaItem? CurrentItem,
    int CurrentIndexOneBased,
    int TotalItems,
    string AppliedTransitionText,
    double ProgressPercentage,
    string StatusTimerText
);

public partial class DisplayWindow : Window
{
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    private static readonly IntPtr HWND_TOPMOST = new(-1);
    private static readonly IntPtr HWND_NOTOPMOST = new(-2);
    private const uint SWP_NOACTIVATE = 0x0010;

    private readonly DispatcherTimer _imageTimer;
    private readonly DispatcherTimer _gifTimer;
    private readonly DispatcherTimer _zone1Timer;
    private readonly DispatcherTimer _zone1GifTimer;
    private readonly DispatcherTimer _zone2Timer;
    private readonly DispatcherTimer _zone2GifTimer;
    private readonly DispatcherTimer _captureTimer;
    private readonly DispatcherTimer _locationSaveDebounceTimer;
    private readonly Random _random = new();

    private List<MediaItem> _allPlaylist = new();
    private List<MediaItem> _fullPlaylist = new();
    private List<MediaItem> _zone1Playlist = new();
    private List<MediaItem> _zone2Playlist = new();

    private List<BitmapSource> _activeGifFrames = new();
    private int _activeGifFrameIndex = 0;
    private System.Windows.Controls.Image? _activeGifTargetImage;

    private List<BitmapSource> _zone1GifFrames = new();
    private int _zone1GifFrameIndex = 0;
    private System.Windows.Controls.Image? _zone1GifTargetImage;

    private List<BitmapSource> _zone2GifFrames = new();
    private int _zone2GifFrameIndex = 0;
    private System.Windows.Controls.Image? _zone2GifTargetImage;

    private ScreenConfig _config = new();
    private int _currentIndex = -1;
    private int _zone1Index = -1;
    private int _zone2Index = -1;
    private DateTime _slideStartedUtc = DateTime.UtcNow;
    private int _currentSlideDurationSec = 200;
    private string _lastAppliedTransitionLabel = "—";
    private string _lastChosenRandomTransition = string.Empty;
    private bool _isMonitorVisible = false;
    private bool _suppressLocationEvents = false;
    private bool _isBehindModals = false;
    private bool _isInitializing = true;

    private IntPtr _capturedHwndZone1 = IntPtr.Zero;
    private string _capturedProcessZone1 = string.Empty;
    private string _capturedTitleZone1 = string.Empty;
    private bool _isZone1FullMode = false;

    private IntPtr _capturedHwndZone2 = IntPtr.Zero;
    private string _capturedProcessZone2 = string.Empty;
    private string _capturedTitleZone2 = string.Empty;

    private int _preferredCaptureSplitZone = 1;
    private bool _isCapturingFrame = false;
    private int _captureFps = 60;

    private static readonly string[] DynamicTransitions =
    {
        "Fundido Suave",
        "Deslizar Izquierda",
        "Deslizar Derecha",
        "Deslizar Arriba",
        "Deslizar Abajo",
        "Zoom Sutil"
    };

    public event Action<MediaItem?, string>? CurrentItemChanged;
    public event Action<int>? LastPlayedIndexChanged;
    public event Action<int, int>? WindowCoordinatesChanged;
    public event Action? ExternalCaptureStopped;

    public Visual CanvasVisual => RootCanvas;
    public string LastAppliedTransitionLabel => _lastAppliedTransitionLabel;
    public bool IsMonitorVisible => _isMonitorVisible;
    public bool IsZone1Capturing => _capturedHwndZone1 != IntPtr.Zero;
    public bool IsZone2Capturing => _capturedHwndZone2 != IntPtr.Zero;
    public bool IsFullScreenCapturing => IsZone1Capturing && _isZone1FullMode && !IsZone2Capturing;
    public bool IsLiveCapturing => IsZone1Capturing || IsZone2Capturing;
    public IntPtr CapturedHwndZone1 => _capturedHwndZone1;
    public string CapturedProcessZone1 => _capturedProcessZone1;
    public string CapturedTitleZone1 => _capturedTitleZone1;
    public IntPtr CapturedHwndZone2 => _capturedHwndZone2;
    public string CapturedProcessZone2 => _capturedProcessZone2;
    public string CapturedTitleZone2 => _capturedTitleZone2;
    public int LiveCaptureTargetZone
    {
        get
        {
            if (IsZone1Capturing && IsZone2Capturing) return 3;
            if (IsZone1Capturing) return _isZone1FullMode ? 0 : 1;
            if (IsZone2Capturing) return 2;
            return 0;
        }
    }
    public int CaptureFps => _captureFps;
    public int CurrentPlayingIndex => _currentIndex >= 0 ? _currentIndex : Math.Max(0, _config.LastPlayedIndex);

    public DisplayWindow()
    {
        _isInitializing = true;
        InitializeComponent();

        _imageTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(200) };
        _imageTimer.Tick += ImageTimer_Tick;

        _gifTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(80) };
        _gifTimer.Tick += GifTimer_Tick;

        _zone1Timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(200) };
        _zone1Timer.Tick += Zone1Timer_Tick;

        _zone1GifTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(80) };
        _zone1GifTimer.Tick += Zone1GifTimer_Tick;

        _zone2Timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(200) };
        _zone2Timer.Tick += Zone2Timer_Tick;

        _zone2GifTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(80) };
        _zone2GifTimer.Tick += Zone2GifTimer_Tick;

        _captureTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
        _captureTimer.Tick += CaptureTimer_Tick;

        _locationSaveDebounceTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(180) };
        _locationSaveDebounceTimer.Tick += (_, _) =>
        {
            _locationSaveDebounceTimer.Stop();
            CommitCurrentWindowCoordinates();
        };

        Closed += (_, _) =>
        {
            _captureTimer.Stop();
            _imageTimer.Stop();
            _gifTimer.Stop();
            _zone1Timer.Stop();
            _zone1GifTimer.Stop();
            _zone2Timer.Stop();
            _zone2GifTimer.Stop();
            _locationSaveDebounceTimer.Stop();
            WindowCaptureService.RestoreAllHiddenWindows();
        };

        _isInitializing = false;
    }

    private void Window_SourceInitialized(object? sender, EventArgs e)
    {
        ApplyWindowCoordinates();
    }

    public void SetMonitorVisibility(bool visible)
    {
        _isMonitorVisible = visible;
        ApplyWindowCoordinates();
    }

    public void SetTemporaryBehindModals(bool behind)
    {
        _isBehindModals = behind;
        if (behind)
        {
            this.Topmost = false;
        }
        else if (this.IsVisible && _isMonitorVisible)
        {
            this.Topmost = true;
        }
    }

    private (double DpiX, double DpiY) GetDpiScale()
    {
        try
        {
            var source = PresentationSource.FromVisual(this);
            if (source?.CompositionTarget != null)
            {
                var matrix = source.CompositionTarget.TransformToDevice;
                if (matrix.M11 > 0 && matrix.M22 > 0)
                {
                    return (matrix.M11, matrix.M22);
                }
            }

            var dpi = VisualTreeHelper.GetDpi(this);
            if (dpi.DpiScaleX > 0 && dpi.DpiScaleY > 0)
            {
                return (dpi.DpiScaleX, dpi.DpiScaleY);
            }
        }
        catch
        {
            // Fallback a escala estándar
        }

        return (1.0, 1.0);
    }

    private void ApplyWindowCoordinates()
    {
        _config ??= new ScreenConfig();
        _suppressLocationEvents = true;
        try
        {
            Cursor = _config.LockScreenArea ? Cursors.Arrow : Cursors.SizeAll;

            int physW = Math.Max(100, _config.Width > 0 ? _config.Width : ScreenConfig.OfficialUdesWidth);
            int physH = Math.Max(100, _config.Height > 0 ? _config.Height : ScreenConfig.OfficialUdesHeight);
            (double dpiX, double dpiY) = GetDpiScale();

            Width = physW / dpiX;
            Height = physH / dpiY;

            if (_isMonitorVisible)
            {
                Left = _config.StartX / dpiX;
                Top = _config.StartY / dpiY;
                Topmost = !_isBehindModals;
            }
            else
            {
                Topmost = false;
                ShowActivated = false;
                Left = -10000;
                Top = -10000;
            }

            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd != IntPtr.Zero)
            {
                IntPtr zOrder = (_isMonitorVisible && !_isBehindModals) ? HWND_TOPMOST : HWND_NOTOPMOST;
                int physX = _isMonitorVisible ? _config.StartX : -10000;
                int physY = _isMonitorVisible ? _config.StartY : -10000;
                SetWindowPos(hwnd, zOrder, physX, physY, physW, physH, SWP_NOACTIVATE);
            }
        }
        finally
        {
            _suppressLocationEvents = false;
        }
    }

    private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (_isInitializing || !_isMonitorVisible || _config.LockScreenArea || e.ButtonState != MouseButtonState.Pressed)
        {
            return;
        }

        try
        {
            DragMove();
            _locationSaveDebounceTimer.Stop();
            CommitCurrentWindowCoordinates();
        }
        catch
        {
            // Ignorar si la ventana dejó de recibir captura del puntero
        }
    }

    private void Window_LocationChanged(object? sender, EventArgs e)
    {
        if (_isInitializing || _suppressLocationEvents || !_isMonitorVisible || _config.LockScreenArea || _locationSaveDebounceTimer == null)
        {
            return;
        }

        if (Left <= -5000 || Top <= -5000)
        {
            return;
        }

        _locationSaveDebounceTimer.Stop();
        _locationSaveDebounceTimer.Start();
    }

    private void CommitCurrentWindowCoordinates()
    {
        if (_config.LockScreenArea || !_isMonitorVisible || Left <= -5000 || Top <= -5000)
        {
            return;
        }

        int newX;
        int newY;
        IntPtr hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd != IntPtr.Zero && GetWindowRect(hwnd, out RECT rect))
        {
            newX = rect.Left;
            newY = rect.Top;
        }
        else
        {
            (double dpiX, double dpiY) = GetDpiScale();
            newX = (int)Math.Round(Left * dpiX);
            newY = (int)Math.Round(Top * dpiY);
        }

        if (newX <= -5000 || newY <= -5000)
        {
            return;
        }

        _config.StartX = newX;
        _config.StartY = newY;
        WindowCoordinatesChanged?.Invoke(newX, newY);
    }

    private static ScreenConfig CloneScreenConfig(ScreenConfig source)
    {
        return new ScreenConfig
        {
            Id = source.Id,
            StartX = source.StartX,
            StartY = source.StartY,
            Width = source.Width,
            Height = source.Height,
            IsPaused = source.IsPaused,
            PauseImagePath = source.PauseImagePath ?? string.Empty,
            PauseStretchMode = source.PauseStretchMode ?? "Uniform",
            CustomTransitionLogoPath = source.CustomTransitionLogoPath ?? string.Empty,
            TransitionSpeedMs = source.TransitionSpeedMs,
            MuteVideos = source.MuteVideos,
            DefaultStretchMode = source.DefaultStretchMode ?? "Fill",
            AutoCopyMedia = source.AutoCopyMedia,
            DefaultDurationSeconds = source.DefaultDurationSeconds,
            StartDisplayHidden = source.StartDisplayHidden,
            LastPlayedIndex = source.LastPlayedIndex,
            LayoutMode = DatabaseService.NormalizeLayoutMode(source.LayoutMode),
            LastCapturedProcess = source.LastCapturedProcess ?? string.Empty,
            LastCapturedTitle = source.LastCapturedTitle ?? string.Empty,
            MediaRetentionDays = DatabaseService.NormalizeRetentionDays(source.MediaRetentionDays),
            AutoCompactOnPlay = source.AutoCompactOnPlay,
            SoftwareRenderMode = source.SoftwareRenderMode,
            LockScreenArea = source.LockScreenArea,
            UpdatedAt = source.UpdatedAt ?? string.Empty
        };
    }

    public void ApplyScreenConfig(ScreenConfig config, bool? monitorVisibleOverride = null)
    {
        if (config == null)
        {
            return;
        }

        bool wasPaused = _config.IsPaused;
        string prevLayout = DatabaseService.NormalizeLayoutMode(_config.LayoutMode);

        _config = CloneScreenConfig(config);
        if (monitorVisibleOverride.HasValue)
        {
            _isMonitorVisible = monitorVisibleOverride.Value;
        }

        ApplyWindowCoordinates();
        ApplyMuteToAllVideos(_config.MuteVideos);
        ApplyLayoutModeVisuals(_config.LayoutMode);

        if (wasPaused != _config.IsPaused || _config.IsPaused)
        {
            UpdatePauseVisuals();
        }
        else if (IsLiveCapturing)
        {
            ApplyActiveExternalCaptureLayout();
        }
        else if (!string.Equals(prevLayout, _config.LayoutMode, StringComparison.OrdinalIgnoreCase) && _allPlaylist.Count > 0)
        {
            ResumeOrPlayCurrentLayout();
        }
    }

    public void SetLayoutMode(string mode)
    {
        string normalized = DatabaseService.NormalizeLayoutMode(mode);
        _config.LayoutMode = normalized;

        if (IsLiveCapturing)
        {
            if (normalized == "Full")
            {
                if (IsZone1Capturing && IsZone2Capturing)
                {
                    RestoreHiddenIfUnique(_capturedHwndZone2, _capturedHwndZone1);
                    _capturedHwndZone2 = IntPtr.Zero;
                    _capturedProcessZone2 = string.Empty;
                    _capturedTitleZone2 = string.Empty;
                    _isZone1FullMode = true;
                }
                else if (IsZone2Capturing && !IsZone1Capturing)
                {
                    _capturedHwndZone1 = _capturedHwndZone2;
                    _capturedProcessZone1 = _capturedProcessZone2;
                    _capturedTitleZone1 = _capturedTitleZone2;
                    _capturedHwndZone2 = IntPtr.Zero;
                    _capturedProcessZone2 = string.Empty;
                    _capturedTitleZone2 = string.Empty;
                    _isZone1FullMode = true;
                }
                else
                {
                    _isZone1FullMode = true;
                }
            }
            else
            {
                _isZone1FullMode = false;
            }

            if (!_config.IsPaused)
            {
                ApplyActiveExternalCaptureLayout();
                SplitLayoutGrid.UpdateLayout();
                RootCanvas.UpdateLayout();
                CaptureAndRenderExternalFrame();
                CurrentItemChanged?.Invoke(null, _lastAppliedTransitionLabel);
            }
            return;
        }

        StopFullPlayback();
        StopZone1SplitPlayback();
        StopZone2Playback();

        _fullPlaylist = _allPlaylist.ToList();
        _zone1Playlist = _allPlaylist.Where(x => x.ScreenZone != 2).ToList();
        _zone2Playlist = _allPlaylist.Where(x => x.ScreenZone == 2).ToList();

        ApplyLayoutModeVisuals(normalized);

        if (!_config.IsPaused && !IsLiveCapturing)
        {
            PauseOverlay.Visibility = Visibility.Collapsed;

            if (normalized == "Full")
            {
                SplitLayoutGrid.Visibility = Visibility.Collapsed;
                SingleMediaContainer.Visibility = Visibility.Visible;
                UpdateFullPlaylist(currentPlayingId: null, restartIfEmptyOrSingle: false, initialStartIndex: null);
            }
            else
            {
                SingleMediaContainer.Visibility = Visibility.Collapsed;
                SplitLayoutGrid.Visibility = Visibility.Visible;
                UpdateZone1SplitPlaylist(currentZone1Id: null, restartIfEmptyOrSingle: false);
                UpdateZone2Playlist(currentZone2Id: null, restartIfEmptyOrSingle: false);

                MediaItem? activeZ1 = (_zone1Index >= 0 && _zone1Index < _zone1Playlist.Count) ? _zone1Playlist[_zone1Index] : null;
                MediaItem? activeZ2 = (_zone2Index >= 0 && _zone2Index < _zone2Playlist.Count) ? _zone2Playlist[_zone2Index] : null;
                string splitLabel = normalized == "SplitVertical"
                    ? "Pantalla dividida 50/50 Vertical"
                    : "Pantalla dividida 50/50 Horizontal";
                CurrentItemChanged?.Invoke(activeZ1 ?? activeZ2, splitLabel);
            }
        }

        SplitLayoutGrid.UpdateLayout();
        RootCanvas.UpdateLayout();
    }

    private void ApplyLayoutModeVisuals(string? layoutMode)
    {
        string mode = DatabaseService.NormalizeLayoutMode(layoutMode);

        if (mode == "SplitVertical")
        {
            SingleMediaContainer.Visibility = Visibility.Collapsed;
            SplitLayoutGrid.Visibility = _config.IsPaused ? Visibility.Collapsed : Visibility.Visible;

            SplitLayoutGrid.ColumnDefinitions.Clear();
            SplitLayoutGrid.RowDefinitions.Clear();
            SplitLayoutGrid.ColumnDefinitions.Add(new System.Windows.Controls.ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            SplitLayoutGrid.ColumnDefinitions.Add(new System.Windows.Controls.ColumnDefinition { Width = new GridLength(1, GridUnitType.Pixel) });
            SplitLayoutGrid.ColumnDefinitions.Add(new System.Windows.Controls.ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            SplitLayoutGrid.RowDefinitions.Add(new System.Windows.Controls.RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            System.Windows.Controls.Grid.SetRow(Zone1Host, 0);
            System.Windows.Controls.Grid.SetColumn(Zone1Host, 0);
            System.Windows.Controls.Grid.SetRow(ZoneDividerBorder, 0);
            System.Windows.Controls.Grid.SetColumn(ZoneDividerBorder, 1);
            System.Windows.Controls.Grid.SetRow(Zone2Host, 0);
            System.Windows.Controls.Grid.SetColumn(Zone2Host, 2);

            ZoneDividerBorder.Width = 1;
            ZoneDividerBorder.Height = double.NaN;
            ZoneDividerBorder.HorizontalAlignment = HorizontalAlignment.Stretch;
            ZoneDividerBorder.VerticalAlignment = VerticalAlignment.Stretch;
            ZoneDividerBorder.Visibility = Visibility.Visible;
        }
        else if (mode == "SplitHorizontal")
        {
            SingleMediaContainer.Visibility = Visibility.Collapsed;
            SplitLayoutGrid.Visibility = _config.IsPaused ? Visibility.Collapsed : Visibility.Visible;

            SplitLayoutGrid.ColumnDefinitions.Clear();
            SplitLayoutGrid.RowDefinitions.Clear();
            SplitLayoutGrid.ColumnDefinitions.Add(new System.Windows.Controls.ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            SplitLayoutGrid.RowDefinitions.Add(new System.Windows.Controls.RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            SplitLayoutGrid.RowDefinitions.Add(new System.Windows.Controls.RowDefinition { Height = new GridLength(1, GridUnitType.Pixel) });
            SplitLayoutGrid.RowDefinitions.Add(new System.Windows.Controls.RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            System.Windows.Controls.Grid.SetRow(Zone1Host, 0);
            System.Windows.Controls.Grid.SetColumn(Zone1Host, 0);
            System.Windows.Controls.Grid.SetRow(ZoneDividerBorder, 1);
            System.Windows.Controls.Grid.SetColumn(ZoneDividerBorder, 0);
            System.Windows.Controls.Grid.SetRow(Zone2Host, 2);
            System.Windows.Controls.Grid.SetColumn(Zone2Host, 0);

            ZoneDividerBorder.Width = double.NaN;
            ZoneDividerBorder.Height = 1;
            ZoneDividerBorder.HorizontalAlignment = HorizontalAlignment.Stretch;
            ZoneDividerBorder.VerticalAlignment = VerticalAlignment.Stretch;
            ZoneDividerBorder.Visibility = Visibility.Visible;
        }
        else
        {
            SplitLayoutGrid.Visibility = Visibility.Collapsed;
            SingleMediaContainer.Visibility = (_config.IsPaused || IsLiveCapturing) ? Visibility.Collapsed : Visibility.Visible;
        }
    }

    private void ApplyMuteToAllVideos(bool mute)
    {
        double vol = mute ? 0.0 : 1.0;
        DisplayVideo.IsMuted = mute;
        DisplayVideo.Volume = vol;
        Zone1DisplayVideo.IsMuted = mute;
        Zone1DisplayVideo.Volume = vol;
        Zone2DisplayVideo.IsMuted = mute;
        Zone2DisplayVideo.Volume = vol;
    }

    public void SetMuteVideos(bool mute)
    {
        _config.MuteVideos = mute;
        ApplyMuteToAllVideos(mute);
    }

    public void SetTransitionSpeed(int speedMs)
    {
        _config.TransitionSpeedMs = speedMs > 0 ? speedMs : 800;
    }

    private static void RestoreHiddenIfUnique(IntPtr targetHwnd, IntPtr otherChannelHwnd)
    {
        if (targetHwnd != IntPtr.Zero && targetHwnd != otherChannelHwnd)
        {
            WindowCaptureService.RestoreHiddenWindow(targetHwnd);
        }
    }

    private void RefreshSplitPlaylistsForCapture()
    {
        _fullPlaylist = _allPlaylist.ToList();
        if (IsZone1Capturing)
        {
            _zone1Playlist = new List<MediaItem>();
        }
        else
        {
            var explicitZone1 = _allPlaylist.Where(x => x.ScreenZone != 2).ToList();
            _zone1Playlist = explicitZone1.Count > 0 ? explicitZone1 : _allPlaylist.ToList();
        }

        if (IsZone2Capturing)
        {
            _zone2Playlist = new List<MediaItem>();
        }
        else
        {
            var explicitZone2 = _allPlaylist.Where(x => x.ScreenZone == 2).ToList();
            _zone2Playlist = explicitZone2.Count > 0 ? explicitZone2 : _allPlaylist.ToList();
        }
    }

    private bool IsSplitViewActive()
    {
        return DatabaseService.NormalizeLayoutMode(_config.LayoutMode) != "Full"
            || IsZone2Capturing
            || (IsZone1Capturing && !_isZone1FullMode);
    }

    public void StartLiveWindowCapture(IntPtr hwnd, string processName, string windowTitle, int targetZone = 0)
    {
        StartExternalWindowCapture(hwnd, processName, windowTitle, targetZone);
    }

    public void StartExternalWindowCapture(IntPtr hwnd, string processName, string title, int targetZone = 0)
    {
        if (!WindowCaptureService.IsHandleValid(hwnd))
        {
            return;
        }

        int normalizedZone = targetZone is 1 or 2 ? targetZone : 0;

        WindowCaptureService.PositionWindowOutsideLedArea(hwnd, _config.StartX, _config.StartY, _config.Width, _config.Height);
        WindowCaptureService.SetActiveCapture(hwnd, processName, title);

        if (normalizedZone == 0)
        {
            RestoreHiddenIfUnique(_capturedHwndZone1, hwnd);
            RestoreHiddenIfUnique(_capturedHwndZone2, hwnd);
            _capturedHwndZone2 = IntPtr.Zero;
            _capturedProcessZone2 = string.Empty;
            _capturedTitleZone2 = string.Empty;

            _capturedHwndZone1 = hwnd;
            _capturedProcessZone1 = processName;
            _capturedTitleZone1 = title;
            _isZone1FullMode = true;
            _config.LayoutMode = "Full";
        }
        else if (normalizedZone == 1)
        {
            RestoreHiddenIfUnique(_capturedHwndZone1, _capturedHwndZone2 == hwnd ? hwnd : (_capturedHwndZone2 != IntPtr.Zero && _capturedHwndZone2 == _capturedHwndZone1 ? _capturedHwndZone2 : hwnd));
            if (_capturedHwndZone1 != IntPtr.Zero && _capturedHwndZone1 != hwnd && _capturedHwndZone1 != _capturedHwndZone2)
            {
                WindowCaptureService.RestoreHiddenWindow(_capturedHwndZone1);
            }

            _capturedHwndZone1 = hwnd;
            _capturedProcessZone1 = processName;
            _capturedTitleZone1 = title;
            _isZone1FullMode = false;
            _preferredCaptureSplitZone = 1;
            if (DatabaseService.NormalizeLayoutMode(_config.LayoutMode) == "Full")
            {
                _config.LayoutMode = "SplitVertical";
            }
        }
        else
        {
            if (_capturedHwndZone2 != IntPtr.Zero && _capturedHwndZone2 != hwnd && _capturedHwndZone2 != _capturedHwndZone1)
            {
                WindowCaptureService.RestoreHiddenWindow(_capturedHwndZone2);
            }

            _capturedHwndZone2 = hwnd;
            _capturedProcessZone2 = processName;
            _capturedTitleZone2 = title;
            _isZone1FullMode = false;
            _preferredCaptureSplitZone = 2;
            if (DatabaseService.NormalizeLayoutMode(_config.LayoutMode) == "Full")
            {
                _config.LayoutMode = "SplitVertical";
            }
        }

        _config.IsPaused = false;
        PauseOverlay.Visibility = Visibility.Collapsed;

        ApplyActiveExternalCaptureLayout();
        SplitLayoutGrid.UpdateLayout();
        RootCanvas.UpdateLayout();

        CaptureAndRenderExternalFrame();
        _captureTimer.Start();

        CurrentItemChanged?.Invoke(null, _lastAppliedTransitionLabel);
    }

    private void ApplyActiveExternalCaptureLayout()
    {
        if (!IsLiveCapturing)
        {
            return;
        }

        string mode = DatabaseService.NormalizeLayoutMode(_config.LayoutMode);
        var currentZone1Id = (_zone1Index >= 0 && _zone1Index < _zone1Playlist.Count)
            ? _zone1Playlist[_zone1Index].Id
            : (int?)null;
        var currentZone2Id = (_zone2Index >= 0 && _zone2Index < _zone2Playlist.Count)
            ? _zone2Playlist[_zone2Index].Id
            : (int?)null;

        if (IsFullScreenCapturing || (mode == "Full" && !IsZone2Capturing))
        {
            _isZone1FullMode = true;
            StopFullPlayback();
            StopZone1SplitPlayback();
            StopZone2Playback();
            MarkPlayingItem(null);

            SingleMediaContainer.Visibility = Visibility.Collapsed;
            SplitLayoutGrid.Visibility = Visibility.Collapsed;
            Zone1LiveCaptureOverlay.Visibility = Visibility.Collapsed;
            Zone2LiveCaptureOverlay.Visibility = Visibility.Collapsed;

            LiveCaptureOverlay.Visibility = Visibility.Visible;
            LiveWindowCaptureImage.Visibility = Visibility.Visible;

            _lastAppliedTransitionLabel = $"Transmisión externa en vivo ({_capturedProcessZone1})";
            return;
        }

        if (mode == "Full")
        {
            mode = "SplitVertical";
            _config.LayoutMode = mode;
        }

        _isZone1FullMode = false;
        StopFullPlayback();
        ApplyLayoutModeVisuals(mode);
        SingleMediaContainer.Visibility = Visibility.Collapsed;
        SplitLayoutGrid.Visibility = Visibility.Visible;

        LiveWindowCaptureImage.Source = null;
        LiveWindowCaptureImage.Visibility = Visibility.Collapsed;
        LiveCaptureOverlay.Visibility = Visibility.Collapsed;

        RefreshSplitPlaylistsForCapture();

        if (IsZone1Capturing)
        {
            StopZone1SplitPlayback();
            Zone1EmptyOverlay.Visibility = Visibility.Collapsed;
            Zone1LiveCaptureOverlay.Visibility = Visibility.Visible;
            Zone1LiveCaptureImage.Visibility = Visibility.Visible;
        }
        else
        {
            Zone1LiveCaptureImage.Source = null;
            Zone1LiveCaptureOverlay.Visibility = Visibility.Collapsed;
            UpdateZone1SplitPlaylist(currentZone1Id: currentZone1Id, restartIfEmptyOrSingle: false);
        }

        if (IsZone2Capturing)
        {
            StopZone2Playback();
            Zone2EmptyOverlay.Visibility = Visibility.Collapsed;
            Zone2LiveCaptureOverlay.Visibility = Visibility.Visible;
            Zone2LiveCaptureImage.Visibility = Visibility.Visible;
        }
        else
        {
            Zone2LiveCaptureImage.Source = null;
            Zone2LiveCaptureOverlay.Visibility = Visibility.Collapsed;
            UpdateZone2Playlist(currentZone2Id: currentZone2Id, restartIfEmptyOrSingle: false);
        }

        if (IsZone1Capturing && IsZone2Capturing)
        {
            _lastAppliedTransitionLabel = $"Zona 1: {_capturedProcessZone1} (50%) | Zona 2: {_capturedProcessZone2} (50%)";
        }
        else if (IsZone1Capturing)
        {
            _lastAppliedTransitionLabel = $"Zona 1: {_capturedProcessZone1} (50%) | Zona 2: Publicidad UDES (50%)";
        }
        else
        {
            _lastAppliedTransitionLabel = $"Zona 1: Publicidad UDES (50%) | Zona 2: {_capturedProcessZone2} (50%)";
        }
    }

    public void SwapExternalCaptureZones()
    {
        if (!IsLiveCapturing)
        {
            return;
        }

        if (DatabaseService.NormalizeLayoutMode(_config.LayoutMode) == "Full")
        {
            _config.LayoutMode = "SplitVertical";
        }

        _isZone1FullMode = false;

        (_capturedHwndZone1, _capturedHwndZone2) = (_capturedHwndZone2, _capturedHwndZone1);
        (_capturedProcessZone1, _capturedProcessZone2) = (_capturedProcessZone2, _capturedProcessZone1);
        (_capturedTitleZone1, _capturedTitleZone2) = (_capturedTitleZone2, _capturedTitleZone1);

        _preferredCaptureSplitZone = IsZone1Capturing ? 1 : 2;
        if (IsZone1Capturing)
        {
            WindowCaptureService.SetActiveCapture(_capturedHwndZone1, _capturedProcessZone1, _capturedTitleZone1);
        }
        else if (IsZone2Capturing)
        {
            WindowCaptureService.SetActiveCapture(_capturedHwndZone2, _capturedProcessZone2, _capturedTitleZone2);
        }

        ApplyActiveExternalCaptureLayout();
        SplitLayoutGrid.UpdateLayout();
        RootCanvas.UpdateLayout();
        CaptureAndRenderExternalFrame();

        CurrentItemChanged?.Invoke(null, _lastAppliedTransitionLabel);
    }

    public void MoveExternalCaptureToZone(int targetZone)
    {
        if (!IsLiveCapturing)
        {
            return;
        }

        int normalized = targetZone == 2 ? 2 : 1;
        if (DatabaseService.NormalizeLayoutMode(_config.LayoutMode) == "Full")
        {
            _config.LayoutMode = "SplitVertical";
        }

        if (IsZone1Capturing && IsZone2Capturing)
        {
            SwapExternalCaptureZones();
            return;
        }

        if ((normalized == 1 && IsZone1Capturing && !_isZone1FullMode) ||
            (normalized == 2 && IsZone2Capturing))
        {
            return;
        }

        SwapExternalCaptureZones();
    }

    public void SetCaptureTargetZone(int targetZone)
    {
        int normalized = targetZone is 1 or 2 ? targetZone : 0;
        if (!IsLiveCapturing)
        {
            return;
        }

        if (normalized == 0)
        {
            SetLayoutMode("Full");
            return;
        }

        MoveExternalCaptureToZone(normalized);
    }

    public void SetCaptureFps(int fps)
    {
        int normalized = fps switch
        {
            25 => 25,
            30 => 30,
            _ => 60
        };

        int intervalMs = normalized switch
        {
            25 => 40,
            30 => 33,
            _ => 16
        };

        _captureFps = normalized;
        _captureTimer.Interval = TimeSpan.FromMilliseconds(intervalMs);
    }

    public void StopLiveWindowCapture(bool resumePlaylist = true)
    {
        StopExternalWindowCapture(resumePlaylist);
    }

    public void StopExternalWindowCapture(bool resumePlaylist = true)
    {
        StopExternalWindowCaptureZone(0, resumePlaylist);
    }

    public void StopExternalWindowCaptureZone(int zone, bool resumePlaylist = true)
    {
        if (zone == 0)
        {
            _captureTimer.Stop();
            _isCapturingFrame = false;

            RestoreHiddenIfUnique(_capturedHwndZone1, IntPtr.Zero);
            RestoreHiddenIfUnique(_capturedHwndZone2, IntPtr.Zero);

            _capturedHwndZone1 = IntPtr.Zero;
            _capturedProcessZone1 = string.Empty;
            _capturedTitleZone1 = string.Empty;
            _isZone1FullMode = false;

            _capturedHwndZone2 = IntPtr.Zero;
            _capturedProcessZone2 = string.Empty;
            _capturedTitleZone2 = string.Empty;

            WindowCaptureService.ClearActiveCapture();

            LiveWindowCaptureImage.Source = null;
            LiveWindowCaptureImage.Visibility = Visibility.Collapsed;
            LiveCaptureOverlay.Visibility = Visibility.Collapsed;

            Zone1LiveCaptureImage.Source = null;
            Zone1LiveCaptureImage.Visibility = Visibility.Collapsed;
            Zone1LiveCaptureOverlay.Visibility = Visibility.Collapsed;

            Zone2LiveCaptureImage.Source = null;
            Zone2LiveCaptureImage.Visibility = Visibility.Collapsed;
            Zone2LiveCaptureOverlay.Visibility = Visibility.Collapsed;

            if (!_config.IsPaused)
            {
                ApplyLayoutModeVisuals(_config.LayoutMode);
                if (resumePlaylist)
                {
                    ResumeOrPlayCurrentLayout();
                }
            }

            CurrentItemChanged?.Invoke(null, _lastAppliedTransitionLabel);
            return;
        }

        if (zone == 1)
        {
            if (!IsZone1Capturing)
            {
                return;
            }

            RestoreHiddenIfUnique(_capturedHwndZone1, _capturedHwndZone2);
            _capturedHwndZone1 = IntPtr.Zero;
            _capturedProcessZone1 = string.Empty;
            _capturedTitleZone1 = string.Empty;
            _isZone1FullMode = false;

            LiveWindowCaptureImage.Source = null;
            LiveWindowCaptureImage.Visibility = Visibility.Collapsed;
            LiveCaptureOverlay.Visibility = Visibility.Collapsed;

            Zone1LiveCaptureImage.Source = null;
            Zone1LiveCaptureImage.Visibility = Visibility.Collapsed;
            Zone1LiveCaptureOverlay.Visibility = Visibility.Collapsed;

            if (IsZone2Capturing)
            {
                WindowCaptureService.SetActiveCapture(_capturedHwndZone2, _capturedProcessZone2, _capturedTitleZone2);
                if (!_config.IsPaused)
                {
                    ApplyActiveExternalCaptureLayout();
                }
            }
            else
            {
                _captureTimer.Stop();
                _isCapturingFrame = false;
                WindowCaptureService.ClearActiveCapture();
                if (!_config.IsPaused)
                {
                    ApplyLayoutModeVisuals(_config.LayoutMode);
                    if (resumePlaylist)
                    {
                        ResumeOrPlayCurrentLayout();
                    }
                }
            }

            CurrentItemChanged?.Invoke(null, _lastAppliedTransitionLabel);
            return;
        }

        if (zone == 2)
        {
            if (!IsZone2Capturing)
            {
                return;
            }

            RestoreHiddenIfUnique(_capturedHwndZone2, _capturedHwndZone1);
            _capturedHwndZone2 = IntPtr.Zero;
            _capturedProcessZone2 = string.Empty;
            _capturedTitleZone2 = string.Empty;

            Zone2LiveCaptureImage.Source = null;
            Zone2LiveCaptureImage.Visibility = Visibility.Collapsed;
            Zone2LiveCaptureOverlay.Visibility = Visibility.Collapsed;

            if (IsZone1Capturing)
            {
                WindowCaptureService.SetActiveCapture(_capturedHwndZone1, _capturedProcessZone1, _capturedTitleZone1);
                if (!_config.IsPaused)
                {
                    ApplyActiveExternalCaptureLayout();
                }
            }
            else
            {
                _captureTimer.Stop();
                _isCapturingFrame = false;
                WindowCaptureService.ClearActiveCapture();
                if (!_config.IsPaused)
                {
                    ApplyLayoutModeVisuals(_config.LayoutMode);
                    if (resumePlaylist)
                    {
                        ResumeOrPlayCurrentLayout();
                    }
                }
            }

            CurrentItemChanged?.Invoke(null, _lastAppliedTransitionLabel);
        }
    }

    private void CaptureTimer_Tick(object? sender, EventArgs e)
    {
        if (!IsLiveCapturing)
        {
            _captureTimer.Stop();
            return;
        }

        if (_isCapturingFrame)
        {
            return;
        }

        bool stoppedAny = false;
        if (IsZone1Capturing && !WindowCaptureService.IsHandleValid(_capturedHwndZone1))
        {
            StopExternalWindowCaptureZone(1, resumePlaylist: !IsZone2Capturing);
            stoppedAny = true;
        }

        if (IsZone2Capturing && !WindowCaptureService.IsHandleValid(_capturedHwndZone2))
        {
            StopExternalWindowCaptureZone(2, resumePlaylist: !IsZone1Capturing);
            stoppedAny = true;
        }

        if (stoppedAny)
        {
            ExternalCaptureStopped?.Invoke();
        }

        if (!IsLiveCapturing)
        {
            _captureTimer.Stop();
            return;
        }

        CaptureAndRenderExternalFrame();
    }

    private void CaptureAndRenderExternalFrame()
    {
        if (!IsLiveCapturing || _isCapturingFrame)
        {
            return;
        }

        _isCapturingFrame = true;
        try
        {
            if (IsZone1Capturing)
            {
                var frame1 = WindowCaptureService.CaptureWindow(
                    _capturedHwndZone1,
                    this.IsVisible,
                    _config.StartX,
                    _config.StartY,
                    _config.Width,
                    _config.Height);
                if (frame1 != null)
                {
                    if (IsFullScreenCapturing)
                    {
                        LiveWindowCaptureImage.Source = frame1;
                    }
                    else
                    {
                        Zone1LiveCaptureImage.Source = frame1;
                    }
                }
            }

            if (IsZone2Capturing)
            {
                var frame2 = WindowCaptureService.CaptureWindow(
                    _capturedHwndZone2,
                    this.IsVisible,
                    _config.StartX,
                    _config.StartY,
                    _config.Width,
                    _config.Height);
                if (frame2 != null)
                {
                    Zone2LiveCaptureImage.Source = frame2;
                }
            }
        }
        finally
        {
            _isCapturingFrame = false;
        }
    }

    public void ResumeOrPlayCurrentLayout()
    {
        if (_config.IsPaused || IsLiveCapturing)
        {
            return;
        }

        PauseOverlay.Visibility = Visibility.Collapsed;
        string mode = DatabaseService.NormalizeLayoutMode(_config.LayoutMode);
        ApplyLayoutModeVisuals(mode);

        if (mode == "Full")
        {
            StopZone1SplitPlayback();
            StopZone2Playback();
            SplitLayoutGrid.Visibility = Visibility.Collapsed;
            SingleMediaContainer.Visibility = Visibility.Visible;

            _fullPlaylist = _allPlaylist.ToList();
            UpdateFullPlaylist(currentPlayingId: null, restartIfEmptyOrSingle: false, initialStartIndex: null);
        }
        else
        {
            StopFullPlayback();
            SingleMediaContainer.Visibility = Visibility.Collapsed;
            SplitLayoutGrid.Visibility = Visibility.Visible;

            _zone1Playlist = _allPlaylist.Where(x => x.ScreenZone != 2).ToList();
            _zone2Playlist = _allPlaylist.Where(x => x.ScreenZone == 2).ToList();

            UpdateZone1SplitPlaylist(currentZone1Id: null, restartIfEmptyOrSingle: false);
            UpdateZone2Playlist(currentZone2Id: null, restartIfEmptyOrSingle: false);
        }
    }

    public void UpdatePlaylist(IEnumerable<MediaItem> items, bool restartIfEmptyOrSingle = false, int? initialStartIndex = null)
    {
        var currentPlayingId = (_currentIndex >= 0 && _currentIndex < _fullPlaylist.Count)
            ? _fullPlaylist[_currentIndex].Id
            : (int?)null;

        var currentZone1Id = (_zone1Index >= 0 && _zone1Index < _zone1Playlist.Count)
            ? _zone1Playlist[_zone1Index].Id
            : (int?)null;

        var currentZone2Id = (_zone2Index >= 0 && _zone2Index < _zone2Playlist.Count)
            ? _zone2Playlist[_zone2Index].Id
            : (int?)null;

        _allPlaylist = items.Where(x => x.IsActive).OrderBy(x => x.DisplayOrder).ToList();

        string mode = DatabaseService.NormalizeLayoutMode(_config.LayoutMode);
        if (mode == "Full")
        {
            _fullPlaylist = _allPlaylist.ToList();
            _zone1Playlist = new List<MediaItem>();
            _zone2Playlist = new List<MediaItem>();
        }
        else
        {
            _fullPlaylist = _allPlaylist.ToList();
            _zone1Playlist = _allPlaylist.Where(x => x.ScreenZone != 2).ToList();
            _zone2Playlist = _allPlaylist.Where(x => x.ScreenZone == 2).ToList();
        }

        if (_config.IsPaused)
        {
            MarkPlayingItem(null);
            return;
        }

        if (IsLiveCapturing)
        {
            if (IsFullScreenCapturing)
            {
                MarkPlayingItem(null);
                return;
            }

            RefreshSplitPlaylistsForCapture();
            if (!IsZone1Capturing)
            {
                UpdateZone1SplitPlaylist(currentZone1Id, restartIfEmptyOrSingle);
            }
            if (!IsZone2Capturing)
            {
                UpdateZone2Playlist(currentZone2Id, restartIfEmptyOrSingle);
            }
            return;
        }

        if (mode == "Full")
        {
            StopZone1SplitPlayback();
            StopZone2Playback();
            SplitLayoutGrid.Visibility = Visibility.Collapsed;
            SingleMediaContainer.Visibility = Visibility.Visible;
            UpdateFullPlaylist(currentPlayingId, restartIfEmptyOrSingle, initialStartIndex);
        }
        else
        {
            StopFullPlayback();
            SingleMediaContainer.Visibility = Visibility.Collapsed;
            SplitLayoutGrid.Visibility = Visibility.Visible;
            UpdateZone1SplitPlaylist(currentZone1Id, restartIfEmptyOrSingle);
            UpdateZone2Playlist(currentZone2Id, restartIfEmptyOrSingle);
        }
    }

    private void UpdateFullPlaylist(int? currentPlayingId, bool restartIfEmptyOrSingle, int? initialStartIndex)
    {
        if (_fullPlaylist.Count == 0)
        {
            StopFullPlayback();
            MarkPlayingItem(null);
            EmptyPlaylistOverlay.Visibility = Visibility.Visible;
            _lastAppliedTransitionLabel = "—";
            CurrentItemChanged?.Invoke(null, _lastAppliedTransitionLabel);
            return;
        }

        EmptyPlaylistOverlay.Visibility = Visibility.Collapsed;

        if (initialStartIndex.HasValue && initialStartIndex.Value >= 0)
        {
            _currentIndex = initialStartIndex.Value % _fullPlaylist.Count;
            PlayCurrentItem();
            return;
        }

        if (currentPlayingId.HasValue && !restartIfEmptyOrSingle)
        {
            int preservedIdx = _fullPlaylist.FindIndex(x => x.Id == currentPlayingId.Value);
            if (preservedIdx >= 0)
            {
                _currentIndex = preservedIdx;
                var activeItem = _fullPlaylist[_currentIndex];
                MarkPlayingItems();
                ApplyItemStretch(activeItem.StretchMode);
                ApplyItemCrop(activeItem);
                if (activeItem.IsImage)
                {
                    int newSec = activeItem.DurationSeconds < 1 ? 200 : activeItem.DurationSeconds;
                    if (newSec != _currentSlideDurationSec)
                    {
                        _currentSlideDurationSec = newSec;
                        var elapsed = (DateTime.UtcNow - _slideStartedUtc).TotalSeconds;
                        var remaining = Math.Max(1.0, _currentSlideDurationSec - elapsed);
                        _imageTimer.Stop();
                        _imageTimer.Interval = TimeSpan.FromSeconds(remaining);
                        _imageTimer.Start();
                    }
                }
                CurrentItemChanged?.Invoke(activeItem, _lastAppliedTransitionLabel);
                return;
            }
        }

        if (_currentIndex < 0 || _currentIndex >= _fullPlaylist.Count || restartIfEmptyOrSingle)
        {
            _currentIndex = 0;
        }

        PlayCurrentItem();
    }

    private void UpdateZone1SplitPlaylist(int? currentZone1Id, bool restartIfEmptyOrSingle)
    {
        if (_zone1Playlist.Count == 0)
        {
            StopZone1SplitPlayback();
            Zone1EmptyOverlay.Visibility = Visibility.Visible;
            MarkPlayingItems();
            return;
        }

        Zone1EmptyOverlay.Visibility = Visibility.Collapsed;

        if (currentZone1Id.HasValue && !restartIfEmptyOrSingle)
        {
            int preservedIdx = _zone1Playlist.FindIndex(x => x.Id == currentZone1Id.Value);
            if (preservedIdx >= 0)
            {
                _zone1Index = preservedIdx;
                var activeZ1 = _zone1Playlist[_zone1Index];
                MarkPlayingItems();
                ApplyZone1ItemStretch(activeZ1.StretchMode);
                ApplyZone1ItemCrop(activeZ1);
                return;
            }
        }

        if (_zone1Index < 0 || _zone1Index >= _zone1Playlist.Count || restartIfEmptyOrSingle)
        {
            _zone1Index = 0;
        }

        PlayZone1SplitCurrentItem();
    }

    private void UpdateZone2Playlist(int? currentZone2Id, bool restartIfEmptyOrSingle)
    {
        if (_zone2Playlist.Count == 0)
        {
            StopZone2Playback();
            Zone2EmptyOverlay.Visibility = Visibility.Visible;
            MarkPlayingItems();
            return;
        }

        Zone2EmptyOverlay.Visibility = Visibility.Collapsed;

        if (currentZone2Id.HasValue && !restartIfEmptyOrSingle)
        {
            int preservedIdx = _zone2Playlist.FindIndex(x => x.Id == currentZone2Id.Value);
            if (preservedIdx >= 0)
            {
                _zone2Index = preservedIdx;
                var activeZ2 = _zone2Playlist[_zone2Index];
                MarkPlayingItems();
                ApplyZone2ItemStretch(activeZ2.StretchMode);
                ApplyZone2ItemCrop(activeZ2);
                return;
            }
        }

        if (_zone2Index < 0 || _zone2Index >= _zone2Playlist.Count || restartIfEmptyOrSingle)
        {
            _zone2Index = 0;
        }

        PlayZone2CurrentItem();
    }

    public void SetPaused(bool isPaused, string pauseImagePath)
    {
        _config.IsPaused = isPaused;
        _config.PauseImagePath = pauseImagePath;
        UpdatePauseVisuals();
    }

    public void UpdatePauseAndLogoConfig(bool isPaused, string pauseImagePath, string pauseStretchMode, string customLogoPath)
    {
        _config.IsPaused = isPaused;
        _config.PauseImagePath = pauseImagePath ?? string.Empty;
        _config.PauseStretchMode = string.IsNullOrWhiteSpace(pauseStretchMode) ? "Uniform" : pauseStretchMode;
        _config.CustomTransitionLogoPath = customLogoPath ?? string.Empty;

        CustomPauseImage.Stretch = ParseStretch(_config.PauseStretchMode);
        if (_config.IsPaused)
        {
            UpdatePauseVisuals();
        }
    }

    public void NextItem()
    {
        if (_config.IsPaused)
        {
            return;
        }

        if (IsLiveCapturing)
        {
            if (!IsZone2Capturing && _zone2Playlist.Count > 0)
            {
                _zone2Index = (_zone2Index + 1) % _zone2Playlist.Count;
                PlayZone2CurrentItem();
            }
            if (!IsZone1Capturing && _zone1Playlist.Count > 0)
            {
                _zone1Index = (_zone1Index + 1) % _zone1Playlist.Count;
                PlayZone1SplitCurrentItem();
            }
            return;
        }

        if (DatabaseService.NormalizeLayoutMode(_config.LayoutMode) == "Full")
        {
            if (_fullPlaylist.Count == 0) return;
            _currentIndex = (_currentIndex + 1) % _fullPlaylist.Count;
            PlayCurrentItem();
        }
        else
        {
            if (_zone1Playlist.Count > 0)
            {
                _zone1Index = (_zone1Index + 1) % _zone1Playlist.Count;
                PlayZone1SplitCurrentItem();
            }
            if (_zone2Playlist.Count > 0)
            {
                _zone2Index = (_zone2Index + 1) % _zone2Playlist.Count;
                PlayZone2CurrentItem();
            }
        }
    }

    public void PlayPrevious()
    {
        if (_config.IsPaused)
        {
            return;
        }

        if (IsLiveCapturing)
        {
            if (!IsZone2Capturing && _zone2Playlist.Count > 0)
            {
                _zone2Index = (_zone2Index - 1 + _zone2Playlist.Count) % _zone2Playlist.Count;
                PlayZone2CurrentItem();
            }
            if (!IsZone1Capturing && _zone1Playlist.Count > 0)
            {
                _zone1Index = (_zone1Index - 1 + _zone1Playlist.Count) % _zone1Playlist.Count;
                PlayZone1SplitCurrentItem();
            }
            return;
        }

        if (DatabaseService.NormalizeLayoutMode(_config.LayoutMode) == "Full")
        {
            if (_fullPlaylist.Count == 0) return;
            _currentIndex = (_currentIndex - 1 + _fullPlaylist.Count) % _fullPlaylist.Count;
            PlayCurrentItem();
        }
        else
        {
            if (_zone1Playlist.Count > 0)
            {
                _zone1Index = (_zone1Index - 1 + _zone1Playlist.Count) % _zone1Playlist.Count;
                PlayZone1SplitCurrentItem();
            }
            if (_zone2Playlist.Count > 0)
            {
                _zone2Index = (_zone2Index - 1 + _zone2Playlist.Count) % _zone2Playlist.Count;
                PlayZone2CurrentItem();
            }
        }
    }

    public void PlaySpecificItem(int index)
    {
        if (_fullPlaylist.Count == 0 || index < 0 || index >= _fullPlaylist.Count)
        {
            return;
        }

        PlaySpecificItem(_fullPlaylist[index]);
    }

    public void PlaySpecificItem(MediaItem item)
    {
        if (IsLiveCapturing)
        {
            StopExternalWindowCapture(resumePlaylist: false);
            ExternalCaptureStopped?.Invoke();
        }

        if (_config.IsPaused)
        {
            _config.IsPaused = false;
            PauseOverlay.Visibility = Visibility.Collapsed;
        }

        string mode = DatabaseService.NormalizeLayoutMode(_config.LayoutMode);
        ApplyLayoutModeVisuals(mode);

        if (mode == "Full")
        {
            int idx = _fullPlaylist.FindIndex(x => x.Id == item.Id);
            if (idx >= 0)
            {
                _currentIndex = idx;
                PlayCurrentItem();
            }
            return;
        }

        int idx1 = _zone1Playlist.FindIndex(x => x.Id == item.Id);
        if (idx1 >= 0)
        {
            _zone1Index = idx1;
            PlayZone1SplitCurrentItem();
            return;
        }

        int idx2 = _zone2Playlist.FindIndex(x => x.Id == item.Id);
        if (idx2 >= 0)
        {
            _zone2Index = idx2;
            PlayZone2CurrentItem();
        }
    }

    public void UpdateCurrentItemStretch(MediaItem item)
    {
        var matchFull = _fullPlaylist.FirstOrDefault(x => x.Id == item.Id);
        if (matchFull != null) matchFull.StretchMode = item.StretchMode;
        if (_currentIndex >= 0 && _currentIndex < _fullPlaylist.Count && _fullPlaylist[_currentIndex].Id == item.Id)
        {
            ApplyItemStretch(item.StretchMode);
        }

        var match1 = _zone1Playlist.FirstOrDefault(x => x.Id == item.Id);
        if (match1 != null) match1.StretchMode = item.StretchMode;
        if (_zone1Index >= 0 && _zone1Index < _zone1Playlist.Count && _zone1Playlist[_zone1Index].Id == item.Id)
        {
            ApplyZone1ItemStretch(item.StretchMode);
        }

        var match2 = _zone2Playlist.FirstOrDefault(x => x.Id == item.Id);
        if (match2 != null) match2.StretchMode = item.StretchMode;
        if (_zone2Index >= 0 && _zone2Index < _zone2Playlist.Count && _zone2Playlist[_zone2Index].Id == item.Id)
        {
            ApplyZone2ItemStretch(item.StretchMode);
        }
    }

    public void UpdateCurrentItemCrop(MediaItem item)
    {
        var matchFull = _fullPlaylist.FirstOrDefault(x => x.Id == item.Id);
        if (matchFull != null)
        {
            matchFull.CropZoom = item.CropZoom;
            matchFull.CropOffsetX = item.CropOffsetX;
            matchFull.CropOffsetY = item.CropOffsetY;
        }
        if (_currentIndex >= 0 && _currentIndex < _fullPlaylist.Count && _fullPlaylist[_currentIndex].Id == item.Id)
        {
            ApplyItemCrop(item);
        }

        var match1 = _zone1Playlist.FirstOrDefault(x => x.Id == item.Id);
        if (match1 != null)
        {
            match1.CropZoom = item.CropZoom;
            match1.CropOffsetX = item.CropOffsetX;
            match1.CropOffsetY = item.CropOffsetY;
        }
        if (_zone1Index >= 0 && _zone1Index < _zone1Playlist.Count && _zone1Playlist[_zone1Index].Id == item.Id)
        {
            ApplyZone1ItemCrop(item);
        }

        var match2 = _zone2Playlist.FirstOrDefault(x => x.Id == item.Id);
        if (match2 != null)
        {
            match2.CropZoom = item.CropZoom;
            match2.CropOffsetX = item.CropOffsetX;
            match2.CropOffsetY = item.CropOffsetY;
        }
        if (_zone2Index >= 0 && _zone2Index < _zone2Playlist.Count && _zone2Playlist[_zone2Index].Id == item.Id)
        {
            ApplyZone2ItemCrop(item);
        }
    }

    public void TriggerTransitionAnimation(string transitionType)
    {
        if (_config.IsPaused || IsLiveCapturing || DatabaseService.NormalizeLayoutMode(_config.LayoutMode) != "Full")
        {
            return;
        }

        if (_fullPlaylist.Count == 0 || _currentIndex < 0 || _currentIndex >= _fullPlaylist.Count)
        {
            return;
        }

        var activeItem = _fullPlaylist[_currentIndex];
        if (activeItem.IsImage)
        {
            _lastAppliedTransitionLabel = ApplyTransitionAnimation(transitionType);
            CurrentItemChanged?.Invoke(activeItem, _lastAppliedTransitionLabel);
        }
    }

    public PlaybackTelemetry GetTelemetry()
    {
        if (_config.IsPaused)
        {
            return new PlaybackTelemetry(
                IsPaused: true,
                IsLiveCapturing: false,
                LiveCaptureProcess: string.Empty,
                CurrentItem: null,
                CurrentIndexOneBased: 0,
                TotalItems: _allPlaylist.Count,
                AppliedTransitionText: "Transición: En pausa",
                ProgressPercentage: 0,
                StatusTimerText: "En pausa (pantalla negra o imagen de pausa)"
            );
        }

        if (IsLiveCapturing)
        {
            string appliedText;
            string statusText;
            string procLabel;

            if (IsZone1Capturing && IsZone2Capturing)
            {
                procLabel = $"{_capturedProcessZone1} + {_capturedProcessZone2}";
                appliedText = $"Zona 1: {_capturedProcessZone1} | Zona 2: {_capturedProcessZone2}";
                statusText = $"Doble transmisión activa: {_capturedProcessZone1} (Z1) y {_capturedProcessZone2} (Z2)";
            }
            else if (IsFullScreenCapturing)
            {
                procLabel = _capturedProcessZone1;
                appliedText = $"Fuente externa: {_capturedProcessZone1}";
                statusText = $"Capturando ventana en vivo: {_capturedTitleZone1}";
            }
            else if (IsZone1Capturing)
            {
                procLabel = _capturedProcessZone1;
                appliedText = $"Fuente externa (Zona 1 50%): {_capturedProcessZone1}";
                statusText = $"Zona 1: {_capturedProcessZone1} | Zona 2: Publicidad UDES";
            }
            else
            {
                procLabel = _capturedProcessZone2;
                appliedText = $"Fuente externa (Zona 2 50%): {_capturedProcessZone2}";
                statusText = $"Zona 1: Publicidad UDES | Zona 2: {_capturedProcessZone2}";
            }

            return new PlaybackTelemetry(
                IsPaused: false,
                IsLiveCapturing: true,
                LiveCaptureProcess: procLabel,
                CurrentItem: null,
                CurrentIndexOneBased: 0,
                TotalItems: _allPlaylist.Count,
                AppliedTransitionText: appliedText,
                ProgressPercentage: 100,
                StatusTimerText: statusText
            );
        }

        string mode = DatabaseService.NormalizeLayoutMode(_config.LayoutMode);
        if (mode != "Full")
        {
            MediaItem? activeZ1 = (_zone1Index >= 0 && _zone1Index < _zone1Playlist.Count) ? _zone1Playlist[_zone1Index] : null;
            MediaItem? activeZ2 = (_zone2Index >= 0 && _zone2Index < _zone2Playlist.Count) ? _zone2Playlist[_zone2Index] : null;
            MediaItem? primary = activeZ1 ?? activeZ2;

            return new PlaybackTelemetry(
                IsPaused: false,
                IsLiveCapturing: false,
                LiveCaptureProcess: string.Empty,
                CurrentItem: primary,
                CurrentIndexOneBased: activeZ1 != null ? (_zone1Index + 1) : (activeZ2 != null ? (_zone2Index + 1) : 0),
                TotalItems: _allPlaylist.Count,
                AppliedTransitionText: mode == "SplitVertical" ? "Pantalla dividida 50/50 Vertical" : "Pantalla dividida 50/50 Horizontal",
                ProgressPercentage: 100,
                StatusTimerText: $"Zona 1: {_zone1Playlist.Count} elem. | Zona 2: {_zone2Playlist.Count} elem."
            );
        }

        if (_fullPlaylist.Count == 0 || _currentIndex < 0 || _currentIndex >= _fullPlaylist.Count)
        {
            return new PlaybackTelemetry(
                IsPaused: false,
                IsLiveCapturing: false,
                LiveCaptureProcess: string.Empty,
                CurrentItem: null,
                CurrentIndexOneBased: 0,
                TotalItems: _allPlaylist.Count,
                AppliedTransitionText: "Transición: —",
                ProgressPercentage: 0,
                StatusTimerText: "Sin anuncios en reproducción"
            );
        }

        var item = _fullPlaylist[_currentIndex];
        int pos = _currentIndex + 1;
        int total = _fullPlaylist.Count;
        string transitionText = $"Transición: {_lastAppliedTransitionLabel}";

        if (item.MediaType == "VIDEO")
        {
            TimeSpan currentPos = TimeSpan.Zero;
            TimeSpan totalDur = TimeSpan.Zero;
            double progress = 0;

            try
            {
                currentPos = DisplayVideo.Position;
                if (DisplayVideo.NaturalDuration.HasTimeSpan)
                {
                    totalDur = DisplayVideo.NaturalDuration.TimeSpan;
                    if (totalDur.TotalSeconds > 0.1)
                    {
                        progress = Math.Clamp((currentPos.TotalSeconds / totalDur.TotalSeconds) * 100.0, 0.0, 100.0);
                    }
                }
            }
            catch
            {
                // Ignorar si MediaElement aún está abriendo el archivo
            }

            string curStr = $"{(int)currentPos.TotalMinutes:D2}:{currentPos.Seconds:D2}";
            string totStr = totalDur > TimeSpan.Zero
                ? $"{(int)totalDur.TotalMinutes:D2}:{totalDur.Seconds:D2}"
                : "--:--";

            return new PlaybackTelemetry(
                IsPaused: false,
                IsLiveCapturing: false,
                LiveCaptureProcess: string.Empty,
                CurrentItem: item,
                CurrentIndexOneBased: pos,
                TotalItems: total,
                AppliedTransitionText: transitionText,
                ProgressPercentage: progress,
                StatusTimerText: $"Video en curso: {curStr} / {totStr}"
            );
        }
        else
        {
            double elapsed = Math.Max(0.0, (DateTime.UtcNow - _slideStartedUtc).TotalSeconds);
            int totalSec = Math.Max(1, _currentSlideDurationSec);
            int remainingSec = Math.Max(0, (int)Math.Ceiling(totalSec - elapsed));
            double progress = Math.Clamp((elapsed / totalSec) * 100.0, 0.0, 100.0);

            return new PlaybackTelemetry(
                IsPaused: false,
                IsLiveCapturing: false,
                LiveCaptureProcess: string.Empty,
                CurrentItem: item,
                CurrentIndexOneBased: pos,
                TotalItems: total,
                AppliedTransitionText: transitionText,
                ProgressPercentage: progress,
                StatusTimerText: $"Restan {remainingSec} s de {totalSec} s"
            );
        }
    }

    private void UpdatePauseVisuals()
    {
        if (_config.IsPaused)
        {
            _captureTimer.Stop();
            StopFullPlayback();
            StopZone1SplitPlayback();
            StopZone2Playback();
            MarkPlayingItem(null);

            SingleMediaContainer.Visibility = Visibility.Collapsed;
            SplitLayoutGrid.Visibility = Visibility.Collapsed;
            LiveCaptureOverlay.Visibility = Visibility.Collapsed;
            Zone1LiveCaptureOverlay.Visibility = Visibility.Collapsed;
            Zone2LiveCaptureOverlay.Visibility = Visibility.Collapsed;
            PauseOverlay.Visibility = Visibility.Visible;

            CustomPauseImage.Stretch = ParseStretch(_config.PauseStretchMode);

            if (!string.IsNullOrWhiteSpace(_config.PauseImagePath) && File.Exists(_config.PauseImagePath))
            {
                try
                {
                    StartImageOrGifOnControl(CustomPauseImage, _config.PauseImagePath, targetSlot: 0);
                    CustomPauseImage.Visibility = Visibility.Visible;
                    DefaultInstitutionalPause.Visibility = Visibility.Collapsed;
                }
                catch
                {
                    CustomPauseImage.Visibility = Visibility.Collapsed;
                    DefaultInstitutionalPause.Visibility = Visibility.Visible;
                }
            }
            else
            {
                CustomPauseImage.Visibility = Visibility.Collapsed;
                DefaultInstitutionalPause.Visibility = Visibility.Visible;
            }

            CurrentItemChanged?.Invoke(null, _lastAppliedTransitionLabel);
        }
        else
        {
            StopGifAnimation();
            PauseOverlay.Visibility = Visibility.Collapsed;

            if (IsLiveCapturing)
            {
                ApplyActiveExternalCaptureLayout();
                SplitLayoutGrid.UpdateLayout();
                RootCanvas.UpdateLayout();
                CaptureAndRenderExternalFrame();
                _captureTimer.Start();
                CurrentItemChanged?.Invoke(null, _lastAppliedTransitionLabel);
                return;
            }

            ResumeOrPlayCurrentLayout();
        }
    }

    private void PlayCurrentItem(int attemptedMissingCount = 0)
    {
        if (_config.IsPaused || IsLiveCapturing || DatabaseService.NormalizeLayoutMode(_config.LayoutMode) != "Full" || _fullPlaylist.Count == 0)
        {
            return;
        }

        _imageTimer.Stop();
        StopGifAnimation();
        SafeStopVideo();

        if (_currentIndex < 0 || _currentIndex >= _fullPlaylist.Count)
        {
            _currentIndex = 0;
        }

        var item = _fullPlaylist[_currentIndex];

        if (string.IsNullOrWhiteSpace(item.FilePath) || !File.Exists(item.FilePath))
        {
            item.FileExistsOnDisk = false;

            if (attemptedMissingCount + 1 >= _fullPlaylist.Count)
            {
                StopFullPlayback();
                MarkPlayingItems();
                EmptyPlaylistOverlay.Visibility = Visibility.Visible;
                _lastAppliedTransitionLabel = "Sin archivos disponibles en disco";
                CurrentItemChanged?.Invoke(null, _lastAppliedTransitionLabel);
                return;
            }

            _currentIndex = (_currentIndex + 1) % _fullPlaylist.Count;
            PlayCurrentItem(attemptedMissingCount + 1);
            return;
        }

        item.FileExistsOnDisk = true;
        EmptyPlaylistOverlay.Visibility = Visibility.Collapsed;
        MarkPlayingItems();
        ApplyItemStretch(item.StretchMode);
        ApplyItemCrop(item);

        // Persistir memoria de posición en SQLite
        LastPlayedIndexChanged?.Invoke(_currentIndex);

        if (item.MediaType == "VIDEO")
        {
            DisplayImage.Visibility = Visibility.Collapsed;
            DisplayVideo.Visibility = Visibility.Visible;
            DisplayVideo.IsMuted = _config.MuteVideos;
            DisplayVideo.Volume = _config.MuteVideos ? 0.0 : 1.0;
            ResetTransforms();
            _lastAppliedTransitionLabel = "Reproducción de Video MP4";
            _slideStartedUtc = DateTime.UtcNow;
            CurrentItemChanged?.Invoke(item, _lastAppliedTransitionLabel);

            try
            {
                DisplayVideo.Source = new Uri(item.FilePath, UriKind.Absolute);
                DisplayVideo.Play();
            }
            catch
            {
                if (_fullPlaylist.Count > 1)
                {
                    Dispatcher.BeginInvoke(new Action(NextItem), DispatcherPriority.Background);
                }
            }
        }
        else
        {
            DisplayVideo.Visibility = Visibility.Collapsed;
            DisplayImage.Visibility = Visibility.Visible;

            try
            {
                StartImageOrGifOnControl(DisplayImage, item.FilePath, targetSlot: 0);
                _lastAppliedTransitionLabel = ApplyTransitionAnimation(item.TransitionType);
            }
            catch
            {
                ResetTransforms();
                _lastAppliedTransitionLabel = "Corte Directo";
            }

            _currentSlideDurationSec = item.DurationSeconds < 1 ? 200 : item.DurationSeconds;
            _slideStartedUtc = DateTime.UtcNow;
            _imageTimer.Interval = TimeSpan.FromSeconds(_currentSlideDurationSec);
            _imageTimer.Start();

            CurrentItemChanged?.Invoke(item, _lastAppliedTransitionLabel);
        }
    }

    private void PlayZone1SplitCurrentItem(int attemptedMissingCount = 0)
    {
        if (_config.IsPaused || !IsSplitViewActive() || IsZone1Capturing)
        {
            return;
        }

        if (_zone1Playlist.Count == 0)
        {
            StopZone1SplitPlayback();
            Zone1EmptyOverlay.Visibility = Visibility.Visible;
            MarkPlayingItems();
            return;
        }

        _zone1Timer.Stop();
        StopZone1GifAnimation();
        SafeStopZone1Video();

        if (_zone1Index < 0 || _zone1Index >= _zone1Playlist.Count)
        {
            _zone1Index = 0;
        }

        var item = _zone1Playlist[_zone1Index];

        if (string.IsNullOrWhiteSpace(item.FilePath) || !File.Exists(item.FilePath))
        {
            item.FileExistsOnDisk = false;
            if (attemptedMissingCount + 1 >= _zone1Playlist.Count)
            {
                StopZone1SplitPlayback();
                Zone1EmptyOverlay.Visibility = Visibility.Visible;
                MarkPlayingItems();
                return;
            }

            _zone1Index = (_zone1Index + 1) % _zone1Playlist.Count;
            PlayZone1SplitCurrentItem(attemptedMissingCount + 1);
            return;
        }

        item.FileExistsOnDisk = true;
        Zone1EmptyOverlay.Visibility = Visibility.Collapsed;
        MarkPlayingItems();
        ApplyZone1ItemStretch(item.StretchMode);
        ApplyZone1ItemCrop(item);

        if (item.MediaType == "VIDEO")
        {
            Zone1DisplayImage.Visibility = Visibility.Collapsed;
            Zone1DisplayVideo.Visibility = Visibility.Visible;
            Zone1DisplayVideo.IsMuted = _config.MuteVideos;
            Zone1DisplayVideo.Volume = _config.MuteVideos ? 0.0 : 1.0;
            ResetZone1Transforms();

            try
            {
                Zone1DisplayVideo.Source = new Uri(item.FilePath, UriKind.Absolute);
                Zone1DisplayVideo.Play();
            }
            catch
            {
                if (_zone1Playlist.Count > 1)
                {
                    Dispatcher.BeginInvoke(new Action(NextZone1Item), DispatcherPriority.Background);
                }
            }
        }
        else
        {
            Zone1DisplayVideo.Visibility = Visibility.Collapsed;
            Zone1DisplayImage.Visibility = Visibility.Visible;

            try
            {
                StartImageOrGifOnControl(Zone1DisplayImage, item.FilePath, targetSlot: 1);
                ApplyZone1FadeAnimation(item.TransitionType);
            }
            catch
            {
                ResetZone1Transforms();
            }

            int durSec = item.DurationSeconds < 1 ? 200 : item.DurationSeconds;
            _zone1Timer.Interval = TimeSpan.FromSeconds(durSec);
            _zone1Timer.Start();
        }
    }

    private void PlayZone2CurrentItem(int attemptedMissingCount = 0)
    {
        if (_config.IsPaused || !IsSplitViewActive() || IsZone2Capturing)
        {
            return;
        }

        if (_zone2Playlist.Count == 0)
        {
            StopZone2Playback();
            Zone2EmptyOverlay.Visibility = Visibility.Visible;
            MarkPlayingItems();
            return;
        }

        _zone2Timer.Stop();
        StopZone2GifAnimation();
        SafeStopZone2Video();

        if (_zone2Index < 0 || _zone2Index >= _zone2Playlist.Count)
        {
            _zone2Index = 0;
        }

        var item = _zone2Playlist[_zone2Index];

        if (string.IsNullOrWhiteSpace(item.FilePath) || !File.Exists(item.FilePath))
        {
            item.FileExistsOnDisk = false;
            if (attemptedMissingCount + 1 >= _zone2Playlist.Count)
            {
                StopZone2Playback();
                Zone2EmptyOverlay.Visibility = Visibility.Visible;
                MarkPlayingItems();
                return;
            }

            _zone2Index = (_zone2Index + 1) % _zone2Playlist.Count;
            PlayZone2CurrentItem(attemptedMissingCount + 1);
            return;
        }

        item.FileExistsOnDisk = true;
        Zone2EmptyOverlay.Visibility = Visibility.Collapsed;
        MarkPlayingItems();
        ApplyZone2ItemStretch(item.StretchMode);
        ApplyZone2ItemCrop(item);

        if (item.MediaType == "VIDEO")
        {
            Zone2DisplayImage.Visibility = Visibility.Collapsed;
            Zone2DisplayVideo.Visibility = Visibility.Visible;
            Zone2DisplayVideo.IsMuted = _config.MuteVideos;
            Zone2DisplayVideo.Volume = _config.MuteVideos ? 0.0 : 1.0;
            ResetZone2Transforms();

            try
            {
                Zone2DisplayVideo.Source = new Uri(item.FilePath, UriKind.Absolute);
                Zone2DisplayVideo.Play();
            }
            catch
            {
                if (_zone2Playlist.Count > 1)
                {
                    Dispatcher.BeginInvoke(new Action(NextZone2Item), DispatcherPriority.Background);
                }
            }
        }
        else
        {
            Zone2DisplayVideo.Visibility = Visibility.Collapsed;
            Zone2DisplayImage.Visibility = Visibility.Visible;

            try
            {
                StartImageOrGifOnControl(Zone2DisplayImage, item.FilePath, targetSlot: 2);
                ApplyZone2FadeAnimation(item.TransitionType);
            }
            catch
            {
                ResetZone2Transforms();
            }

            int durSec = item.DurationSeconds < 1 ? 200 : item.DurationSeconds;
            _zone2Timer.Interval = TimeSpan.FromSeconds(durSec);
            _zone2Timer.Start();
        }
    }

    private void NextZone1Item()
    {
        if (_config.IsPaused || !IsSplitViewActive() || _zone1Playlist.Count == 0 || IsZone1Capturing)
        {
            return;
        }

        _zone1Index = (_zone1Index + 1) % _zone1Playlist.Count;
        PlayZone1SplitCurrentItem();
    }

    private void NextZone2Item()
    {
        if (_config.IsPaused || !IsSplitViewActive() || _zone2Playlist.Count == 0 || IsZone2Capturing)
        {
            return;
        }

        _zone2Index = (_zone2Index + 1) % _zone2Playlist.Count;
        PlayZone2CurrentItem();
    }

    private void MarkPlayingItem(MediaItem? activeItem)
    {
        foreach (var entry in _allPlaylist)
        {
            entry.IsCurrentlyPlaying = activeItem != null && entry.Id == activeItem.Id;
        }
    }

    private void MarkPlayingItems()
    {
        if (IsLiveCapturing)
        {
            if (IsZone1Capturing && IsZone2Capturing)
            {
                MarkPlayingItem(null);
                return;
            }
            if (IsZone1Capturing && !_isZone1FullMode)
            {
                var z2 = (_zone2Index >= 0 && _zone2Index < _zone2Playlist.Count) ? _zone2Playlist[_zone2Index] : null;
                MarkPlayingItem(z2);
                return;
            }
            if (IsZone2Capturing)
            {
                var z1 = (_zone1Index >= 0 && _zone1Index < _zone1Playlist.Count) ? _zone1Playlist[_zone1Index] : null;
                MarkPlayingItem(z1);
                return;
            }

            MarkPlayingItem(null);
            return;
        }

        if (DatabaseService.NormalizeLayoutMode(_config.LayoutMode) == "Full")
        {
            var activeFull = (_currentIndex >= 0 && _currentIndex < _fullPlaylist.Count) ? _fullPlaylist[_currentIndex] : null;
            MarkPlayingItem(activeFull);
            return;
        }

        var active1 = (_zone1Index >= 0 && _zone1Index < _zone1Playlist.Count) ? _zone1Playlist[_zone1Index] : null;
        var active2 = (_zone2Index >= 0 && _zone2Index < _zone2Playlist.Count) ? _zone2Playlist[_zone2Index] : null;

        foreach (var entry in _allPlaylist)
        {
            entry.IsCurrentlyPlaying =
                (active1 != null && entry.Id == active1.Id) ||
                (active2 != null && entry.Id == active2.Id);
        }
    }

    private static Stretch ParseStretch(string? stretchMode)
    {
        if (string.Equals(stretchMode, "Uniform", StringComparison.OrdinalIgnoreCase))
        {
            return Stretch.Uniform;
        }
        if (string.Equals(stretchMode, "UniformToFill", StringComparison.OrdinalIgnoreCase))
        {
            return Stretch.UniformToFill;
        }
        return Stretch.Fill;
    }

    private void ApplyItemStretch(string? stretchMode)
    {
        Stretch stretch = ParseStretch(stretchMode);
        DisplayImage.Stretch = stretch;
        DisplayVideo.Stretch = stretch;
    }

    private void ApplyZone1ItemStretch(string? stretchMode)
    {
        Stretch stretch = ParseStretch(stretchMode);
        Zone1DisplayImage.Stretch = stretch;
        Zone1DisplayVideo.Stretch = stretch;
    }

    private void ApplyZone2ItemStretch(string? stretchMode)
    {
        Stretch stretch = ParseStretch(stretchMode);
        Zone2DisplayImage.Stretch = stretch;
        Zone2DisplayVideo.Stretch = stretch;
    }

    private void ApplyItemCrop(MediaItem item)
    {
        if (CropScale != null)
        {
            double zoom = Math.Clamp(item.CropZoom, 1.0, 2.5);
            CropScale.ScaleX = zoom;
            CropScale.ScaleY = zoom;
        }

        if (CropTranslate != null)
        {
            CropTranslate.X = Math.Clamp(item.CropOffsetX, -200.0, 200.0);
            CropTranslate.Y = Math.Clamp(item.CropOffsetY, -200.0, 200.0);
        }
    }

    private void ApplyZone1ItemCrop(MediaItem item)
    {
        if (Zone1CropScale != null)
        {
            double zoom = Math.Clamp(item.CropZoom, 1.0, 2.5);
            Zone1CropScale.ScaleX = zoom;
            Zone1CropScale.ScaleY = zoom;
        }

        if (Zone1CropTranslate != null)
        {
            Zone1CropTranslate.X = Math.Clamp(item.CropOffsetX, -200.0, 200.0);
            Zone1CropTranslate.Y = Math.Clamp(item.CropOffsetY, -200.0, 200.0);
        }
    }

    private void ApplyZone2ItemCrop(MediaItem item)
    {
        if (Zone2CropScale != null)
        {
            double zoom = Math.Clamp(item.CropZoom, 1.0, 2.5);
            Zone2CropScale.ScaleX = zoom;
            Zone2CropScale.ScaleY = zoom;
        }

        if (Zone2CropTranslate != null)
        {
            Zone2CropTranslate.X = Math.Clamp(item.CropOffsetX, -200.0, 200.0);
            Zone2CropTranslate.Y = Math.Clamp(item.CropOffsetY, -200.0, 200.0);
        }
    }

    private string ApplyTransitionAnimation(string transitionType)
    {
        ResetTransforms();

        var requested = DatabaseService.NormalizeTransitionType(transitionType);
        string chosen = requested;
        string labelForUi = requested;

        if (requested.Equals("Aleatoria", StringComparison.OrdinalIgnoreCase))
        {
            var candidates = DynamicTransitions
                .Where(t => !string.Equals(t, _lastChosenRandomTransition, StringComparison.OrdinalIgnoreCase))
                .ToArray();
            if (candidates.Length == 0)
            {
                candidates = DynamicTransitions;
            }

            chosen = candidates[_random.Next(candidates.Length)];
            _lastChosenRandomTransition = chosen;
            labelForUi = $"Aleatoria ({chosen})";
        }

        if (chosen.Equals("Corte Directo", StringComparison.OrdinalIgnoreCase))
        {
            return labelForUi;
        }

        var duration = new Duration(TimeSpan.FromMilliseconds(_config.TransitionSpeedMs > 0 ? _config.TransitionSpeedMs : 800));
        var sb = new Storyboard();

        double canvasWidth = ActualWidth > 0 ? ActualWidth : (_config.Width > 0 ? _config.Width : 640);
        double canvasHeight = ActualHeight > 0 ? ActualHeight : (_config.Height > 0 ? _config.Height : 480);
        PlaybackContainer.RenderTransformOrigin = new Point(0.5, 0.5);

        if (chosen.Equals("Zoom Sutil", StringComparison.OrdinalIgnoreCase))
        {
            var cubicOut = new CubicEase { EasingMode = EasingMode.EaseOut };
            var scaleX = new DoubleAnimation(1.08, 1.0, duration) { EasingFunction = cubicOut };
            var scaleY = new DoubleAnimation(1.08, 1.0, duration) { EasingFunction = cubicOut };
            var fade = new DoubleAnimation(0.0, 1.0, duration) { EasingFunction = cubicOut };

            Storyboard.SetTarget(scaleX, PlaybackContainer);
            Storyboard.SetTargetProperty(scaleX, new PropertyPath("(UIElement.RenderTransform).(TransformGroup.Children)[0].(ScaleTransform.ScaleX)"));
            Storyboard.SetTarget(scaleY, PlaybackContainer);
            Storyboard.SetTargetProperty(scaleY, new PropertyPath("(UIElement.RenderTransform).(TransformGroup.Children)[0].(ScaleTransform.ScaleY)"));
            Storyboard.SetTarget(fade, PlaybackContainer);
            Storyboard.SetTargetProperty(fade, new PropertyPath(OpacityProperty));

            sb.Children.Add(scaleX);
            sb.Children.Add(scaleY);
            sb.Children.Add(fade);
        }
        else if (chosen.Equals("Deslizar Izquierda", StringComparison.OrdinalIgnoreCase))
        {
            var quarticOut = new QuarticEase { EasingMode = EasingMode.EaseOut };
            var slideX = new DoubleAnimation(canvasWidth * 0.45, 0.0, duration) { EasingFunction = quarticOut };
            var fade = new DoubleAnimation(0.15, 1.0, duration) { EasingFunction = quarticOut };

            Storyboard.SetTarget(slideX, PlaybackContainer);
            Storyboard.SetTargetProperty(slideX, new PropertyPath("(UIElement.RenderTransform).(TransformGroup.Children)[1].(TranslateTransform.X)"));
            Storyboard.SetTarget(fade, PlaybackContainer);
            Storyboard.SetTargetProperty(fade, new PropertyPath(OpacityProperty));

            sb.Children.Add(slideX);
            sb.Children.Add(fade);
        }
        else if (chosen.Equals("Deslizar Derecha", StringComparison.OrdinalIgnoreCase))
        {
            var quarticOut = new QuarticEase { EasingMode = EasingMode.EaseOut };
            var slideX = new DoubleAnimation(-canvasWidth * 0.45, 0.0, duration) { EasingFunction = quarticOut };
            var fade = new DoubleAnimation(0.15, 1.0, duration) { EasingFunction = quarticOut };

            Storyboard.SetTarget(slideX, PlaybackContainer);
            Storyboard.SetTargetProperty(slideX, new PropertyPath("(UIElement.RenderTransform).(TransformGroup.Children)[1].(TranslateTransform.X)"));
            Storyboard.SetTarget(fade, PlaybackContainer);
            Storyboard.SetTargetProperty(fade, new PropertyPath(OpacityProperty));

            sb.Children.Add(slideX);
            sb.Children.Add(fade);
        }
        else if (chosen.Equals("Deslizar Arriba", StringComparison.OrdinalIgnoreCase))
        {
            var quarticOut = new QuarticEase { EasingMode = EasingMode.EaseOut };
            var slideY = new DoubleAnimation(canvasHeight * 0.35, 0.0, duration) { EasingFunction = quarticOut };
            var fade = new DoubleAnimation(0.15, 1.0, duration) { EasingFunction = quarticOut };

            Storyboard.SetTarget(slideY, PlaybackContainer);
            Storyboard.SetTargetProperty(slideY, new PropertyPath("(UIElement.RenderTransform).(TransformGroup.Children)[1].(TranslateTransform.Y)"));
            Storyboard.SetTarget(fade, PlaybackContainer);
            Storyboard.SetTargetProperty(fade, new PropertyPath(OpacityProperty));

            sb.Children.Add(slideY);
            sb.Children.Add(fade);
        }
        else if (chosen.Equals("Deslizar Abajo", StringComparison.OrdinalIgnoreCase))
        {
            var quarticOut = new QuarticEase { EasingMode = EasingMode.EaseOut };
            var slideY = new DoubleAnimation(-canvasHeight * 0.35, 0.0, duration) { EasingFunction = quarticOut };
            var fade = new DoubleAnimation(0.15, 1.0, duration) { EasingFunction = quarticOut };

            Storyboard.SetTarget(slideY, PlaybackContainer);
            Storyboard.SetTargetProperty(slideY, new PropertyPath("(UIElement.RenderTransform).(TransformGroup.Children)[1].(TranslateTransform.Y)"));
            Storyboard.SetTarget(fade, PlaybackContainer);
            Storyboard.SetTargetProperty(fade, new PropertyPath(OpacityProperty));

            sb.Children.Add(slideY);
            sb.Children.Add(fade);
        }
        else
        {
            var sineOut = new SineEase { EasingMode = EasingMode.EaseOut };
            var fade = new DoubleAnimation(0.0, 1.0, duration) { EasingFunction = sineOut };
            Storyboard.SetTarget(fade, PlaybackContainer);
            Storyboard.SetTargetProperty(fade, new PropertyPath(OpacityProperty));
            sb.Children.Add(fade);
        }

        sb.Begin();
        return labelForUi;
    }

    private void ApplyZone1FadeAnimation(string transitionType)
    {
        ResetZone1Transforms();
        var normalized = DatabaseService.NormalizeTransitionType(transitionType);
        if (normalized.Equals("Corte Directo", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var duration = new Duration(TimeSpan.FromMilliseconds(_config.TransitionSpeedMs > 0 ? _config.TransitionSpeedMs : 800));
        var fade = new DoubleAnimation(0.0, 1.0, duration) { EasingFunction = new SineEase { EasingMode = EasingMode.EaseOut } };
        Zone1PlaybackContainer.BeginAnimation(OpacityProperty, fade);
    }

    private void ApplyZone2FadeAnimation(string transitionType)
    {
        ResetZone2Transforms();
        var normalized = DatabaseService.NormalizeTransitionType(transitionType);
        if (normalized.Equals("Corte Directo", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var duration = new Duration(TimeSpan.FromMilliseconds(_config.TransitionSpeedMs > 0 ? _config.TransitionSpeedMs : 800));
        var fade = new DoubleAnimation(0.0, 1.0, duration) { EasingFunction = new SineEase { EasingMode = EasingMode.EaseOut } };
        Zone2PlaybackContainer.BeginAnimation(OpacityProperty, fade);
    }

    private void ResetTransforms()
    {
        if (PlaybackContainer.RenderTransform is not TransformGroup group || group.Children.Count < 2)
        {
            var newGroup = new TransformGroup();
            newGroup.Children.Add(SlideScale ?? new ScaleTransform(1.0, 1.0));
            newGroup.Children.Add(SlideTranslate ?? new TranslateTransform(0.0, 0.0));
            PlaybackContainer.RenderTransform = newGroup;
        }

        if (PlaybackContainer.Effect is not BlurEffect)
        {
            PlaybackContainer.Effect = SlideBlur ?? new BlurEffect { Radius = 0, KernelType = KernelType.Gaussian };
        }
        else if (PlaybackContainer.Effect is BlurEffect blurEffect)
        {
            blurEffect.BeginAnimation(BlurEffect.RadiusProperty, null);
            blurEffect.Radius = 0;
        }

        PlaybackContainer.BeginAnimation(OpacityProperty, null);
        PlaybackContainer.Opacity = 1.0;

        if (SlideTranslate != null)
        {
            SlideTranslate.BeginAnimation(TranslateTransform.XProperty, null);
            SlideTranslate.BeginAnimation(TranslateTransform.YProperty, null);
            SlideTranslate.X = 0;
            SlideTranslate.Y = 0;
        }

        if (SlideScale != null)
        {
            SlideScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
            SlideScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
            SlideScale.ScaleX = 1.0;
            SlideScale.ScaleY = 1.0;
        }
    }

    private void ResetZone1Transforms()
    {
        Zone1PlaybackContainer.BeginAnimation(OpacityProperty, null);
        Zone1PlaybackContainer.Opacity = 1.0;

        if (Zone1SlideTranslate != null)
        {
            Zone1SlideTranslate.BeginAnimation(TranslateTransform.XProperty, null);
            Zone1SlideTranslate.BeginAnimation(TranslateTransform.YProperty, null);
            Zone1SlideTranslate.X = 0;
            Zone1SlideTranslate.Y = 0;
        }

        if (Zone1SlideScale != null)
        {
            Zone1SlideScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
            Zone1SlideScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
            Zone1SlideScale.ScaleX = 1.0;
            Zone1SlideScale.ScaleY = 1.0;
        }
    }

    private void ResetZone2Transforms()
    {
        Zone2PlaybackContainer.BeginAnimation(OpacityProperty, null);
        Zone2PlaybackContainer.Opacity = 1.0;

        if (Zone2SlideTranslate != null)
        {
            Zone2SlideTranslate.BeginAnimation(TranslateTransform.XProperty, null);
            Zone2SlideTranslate.BeginAnimation(TranslateTransform.YProperty, null);
            Zone2SlideTranslate.X = 0;
            Zone2SlideTranslate.Y = 0;
        }

        if (Zone2SlideScale != null)
        {
            Zone2SlideScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
            Zone2SlideScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
            Zone2SlideScale.ScaleX = 1.0;
            Zone2SlideScale.ScaleY = 1.0;
        }
    }

    private void StartImageOrGifOnControl(System.Windows.Controls.Image targetImage, string filePath, int targetSlot)
    {
        if (targetSlot == 1)
        {
            StopZone1GifAnimation();
        }
        else if (targetSlot == 2)
        {
            StopZone2GifAnimation();
        }
        else
        {
            StopGifAnimation();
        }

        var ext = Path.GetExtension(filePath).ToLowerInvariant();
        if (ext == ".gif")
        {
            var decoder = new GifBitmapDecoder(
                new Uri(filePath, UriKind.Absolute),
                BitmapCreateOptions.PreservePixelFormat,
                BitmapCacheOption.OnLoad);

            if (decoder.Frames.Count > 0)
            {
                var frames = new List<BitmapSource>(decoder.Frames.Count);
                foreach (var frame in decoder.Frames)
                {
                    if (frame.CanFreeze && !frame.IsFrozen)
                    {
                        frame.Freeze();
                    }
                    frames.Add(frame);
                }

                targetImage.Source = frames[0];

                if (frames.Count > 1)
                {
                    if (targetSlot == 1)
                    {
                        _zone1GifFrames = frames;
                        _zone1GifFrameIndex = 0;
                        _zone1GifTargetImage = targetImage;
                        _zone1GifTimer.Start();
                    }
                    else if (targetSlot == 2)
                    {
                        _zone2GifFrames = frames;
                        _zone2GifFrameIndex = 0;
                        _zone2GifTargetImage = targetImage;
                        _zone2GifTimer.Start();
                    }
                    else
                    {
                        _activeGifFrames = frames;
                        _activeGifFrameIndex = 0;
                        _activeGifTargetImage = targetImage;
                        _gifTimer.Start();
                    }
                }
                return;
            }
        }

        targetImage.Source = LoadBitmap(filePath);
    }

    private void StopGifAnimation()
    {
        _gifTimer.Stop();
        _activeGifFrames.Clear();
        _activeGifFrameIndex = 0;
        _activeGifTargetImage = null;
    }

    private void StopZone1GifAnimation()
    {
        _zone1GifTimer.Stop();
        _zone1GifFrames.Clear();
        _zone1GifFrameIndex = 0;
        _zone1GifTargetImage = null;
    }

    private void StopZone2GifAnimation()
    {
        _zone2GifTimer.Stop();
        _zone2GifFrames.Clear();
        _zone2GifFrameIndex = 0;
        _zone2GifTargetImage = null;
    }

    private void GifTimer_Tick(object? sender, EventArgs e)
    {
        if (_activeGifTargetImage == null || _activeGifFrames.Count <= 1)
        {
            _gifTimer.Stop();
            return;
        }

        _activeGifFrameIndex = (_activeGifFrameIndex + 1) % _activeGifFrames.Count;
        _activeGifTargetImage.Source = _activeGifFrames[_activeGifFrameIndex];
    }

    private void Zone1GifTimer_Tick(object? sender, EventArgs e)
    {
        if (_zone1GifTargetImage == null || _zone1GifFrames.Count <= 1)
        {
            _zone1GifTimer.Stop();
            return;
        }

        _zone1GifFrameIndex = (_zone1GifFrameIndex + 1) % _zone1GifFrames.Count;
        _zone1GifTargetImage.Source = _zone1GifFrames[_zone1GifFrameIndex];
    }

    private void Zone2GifTimer_Tick(object? sender, EventArgs e)
    {
        if (_zone2GifTargetImage == null || _zone2GifFrames.Count <= 1)
        {
            _zone2GifTimer.Stop();
            return;
        }

        _zone2GifFrameIndex = (_zone2GifFrameIndex + 1) % _zone2GifFrames.Count;
        _zone2GifTargetImage.Source = _zone2GifFrames[_zone2GifFrameIndex];
    }

    private void SafeStopVideo()
    {
        try
        {
            DisplayVideo.Stop();
            DisplayVideo.Source = null;
        }
        catch
        {
            // Ignorar si MediaElement no tiene medio cargado
        }
    }

    private void SafeStopZone1Video()
    {
        try
        {
            Zone1DisplayVideo.Stop();
            Zone1DisplayVideo.Source = null;
        }
        catch
        {
            // Ignorar si MediaElement no tiene medio cargado
        }
    }

    private void SafeStopZone2Video()
    {
        try
        {
            Zone2DisplayVideo.Stop();
            Zone2DisplayVideo.Source = null;
        }
        catch
        {
            // Ignorar si MediaElement no tiene medio cargado
        }
    }

    private void StopFullPlayback()
    {
        _imageTimer.Stop();
        StopGifAnimation();
        SafeStopVideo();
        DisplayImage.Visibility = Visibility.Collapsed;
        DisplayVideo.Visibility = Visibility.Collapsed;
    }

    private void StopZone1SplitPlayback()
    {
        _zone1Timer.Stop();
        StopZone1GifAnimation();
        SafeStopZone1Video();
        Zone1DisplayImage.Visibility = Visibility.Collapsed;
        Zone1DisplayVideo.Visibility = Visibility.Collapsed;
    }

    private void StopZone2Playback()
    {
        _zone2Timer.Stop();
        StopZone2GifAnimation();
        SafeStopZone2Video();
        Zone2DisplayImage.Visibility = Visibility.Collapsed;
        Zone2DisplayVideo.Visibility = Visibility.Collapsed;
    }

    private static BitmapImage LoadBitmap(string path)
    {
        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.UriSource = new Uri(path, UriKind.Absolute);
        bitmap.EndInit();
        bitmap.Freeze();
        return bitmap;
    }

    private void ImageTimer_Tick(object? sender, EventArgs e)
    {
        NextItem();
    }

    private void Zone1Timer_Tick(object? sender, EventArgs e)
    {
        NextZone1Item();
    }

    private void Zone2Timer_Tick(object? sender, EventArgs e)
    {
        NextZone2Item();
    }

    private void DisplayVideo_MediaEnded(object sender, RoutedEventArgs e)
    {
        NextItem();
    }

    private void DisplayVideo_MediaFailed(object? sender, ExceptionRoutedEventArgs e)
    {
        NextItem();
    }

    private void Zone1DisplayVideo_MediaEnded(object sender, RoutedEventArgs e)
    {
        NextZone1Item();
    }

    private void Zone1DisplayVideo_MediaFailed(object? sender, ExceptionRoutedEventArgs e)
    {
        NextZone1Item();
    }

    private void Zone2DisplayVideo_MediaEnded(object sender, RoutedEventArgs e)
    {
        NextZone2Item();
    }

    private void Zone2DisplayVideo_MediaFailed(object? sender, ExceptionRoutedEventArgs e)
    {
        NextZone2Item();
    }
}
