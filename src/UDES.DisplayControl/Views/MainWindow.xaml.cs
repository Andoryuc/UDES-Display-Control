using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Microsoft.Win32;
using UDES.DisplayControl.Models;
using UDES.DisplayControl.Services;

namespace UDES.DisplayControl.Views;

public partial class MainWindow : Window, INotifyPropertyChanged
{
    private enum BulkSelectionMode
    {
        None,
        AssignZone1,
        AssignZone2,
        Delete
    }

    private readonly DatabaseService _dbService;
    private readonly DispatcherTimer _telemetryTimer;
    private readonly DispatcherTimer _saveToastTimer;
    private readonly DispatcherTimer _dragAutoScrollTimer;
    private DisplayWindow? _displayWindow;
    private ScreenConfig _screenConfig;
    private Point _dragStartPoint;
    private MediaItem? _pendingDragItem;
    private MediaItem? _activeDraggedItem;
    private MediaItem? _selectedInsertAnchorItem;
    private ScrollViewer? _playlistScrollViewer;
    private Point _lastDragPosInList;
    private double _dragAutoScrollDelta;
    private bool _canStartDrag;
    private bool _didDragOccur;
    private bool _isInitializing = true;
    private bool _isLoadingUi;
    private bool _isDisplayWindowVisible;
    private bool _isCompactMode;
    private bool _allowClose;
    private BulkSelectionMode _bulkSelectionMode = BulkSelectionMode.None;

    public ObservableCollection<MediaItem> MediaItems { get; } = new();

    public bool IsBulkSelectionActive => _bulkSelectionMode != BulkSelectionMode.None;

    public bool IsSplitLayout =>
        !string.Equals(DatabaseService.NormalizeLayoutMode(_screenConfig.LayoutMode), "Full", StringComparison.OrdinalIgnoreCase);

    public bool IsSplitHorizontal =>
        string.Equals(DatabaseService.NormalizeLayoutMode(_screenConfig.LayoutMode), "SplitHorizontal", StringComparison.OrdinalIgnoreCase);

    public string SplitZone1PreviewLabel => IsSplitHorizontal ? "Zona 1: Superior" : "Zona 1: Izquierda";

    public string SplitZone2PreviewLabel => IsSplitHorizontal ? "Zona 2: Inferior" : "Zona 2: Derecha";

    public List<string> TransitionOptions { get; } = new()
    {
        "Aleatoria",
        "Fundido Suave",
        "Deslizar Izquierda",
        "Deslizar Derecha",
        "Deslizar Arriba",
        "Deslizar Abajo",
        "Zoom Sutil",
        "Corte Directo"
    };

    public List<KeyValuePair<string, string>> StretchModeOptions { get; } = new()
    {
        new("Uniform", "Proporcional"),
        new("Fill", "Rellenar Pantalla"),
        new("UniformToFill", "Recorte Centrado")
    };

    public List<KeyValuePair<int, string>> TransitionSpeedOptions { get; } = new()
    {
        new(400, "Rápida (0.4 s)"),
        new(800, "Normal (0.8 s)"),
        new(1500, "Suave (1.5 s)")
    };

    public List<KeyValuePair<string, string>> LayoutModeOptions { get; } = new()
    {
        new("Full", "Pantalla Completa (100%)"),
        new("SplitVertical", "División Vertical — Izquierda / Derecha (50/50)"),
        new("SplitHorizontal", "División Horizontal — Superior / Inferior (50/50)")
    };

    private static readonly HashSet<string> SupportedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".gif", ".mp4"
    };

    public event PropertyChangedEventHandler? PropertyChanged;

    public MainWindow()
    {
        _isInitializing = true;
        _isLoadingUi = true;
        _dbService = new DatabaseService();
        _screenConfig = _dbService.GetScreenConfig();
        _screenConfig.AutoCopyMedia = true;
        _screenConfig.LayoutMode = DatabaseService.NormalizeLayoutMode(_screenConfig.LayoutMode);
        _isDisplayWindowVisible = !_screenConfig.StartDisplayHidden;

        InitializeComponent();
        DataContext = this;
        PlaylistListBox.ItemsSource = MediaItems;

        ImgHeaderLogo.Source = BrandAssetService.LoadLogoBlanco();
        ImgFooterLogo.Source = BrandAssetService.LoadLogoColor();

        CmbLayoutMode.ItemsSource = LayoutModeOptions;
        CmbLayoutMode.SelectedValue = _screenConfig.LayoutMode;

        CmbTransitionSpeed.ItemsSource = TransitionSpeedOptions;
        int initialSpeed = _screenConfig.TransitionSpeedMs is 400 or 800 or 1500
            ? _screenConfig.TransitionSpeedMs
            : 800;
        CmbTransitionSpeed.SelectedValue = initialSpeed;

        ChkMuteVideos.IsChecked = _screenConfig.MuteVideos;
        TxtGlobalDuration.Text = (_screenConfig.DefaultDurationSeconds < 1 ? 200 : _screenConfig.DefaultDurationSeconds).ToString();
        CmbGlobalStretchMode.SelectedValue = string.IsNullOrWhiteSpace(_screenConfig.DefaultStretchMode)
            ? "Fill"
            : _screenConfig.DefaultStretchMode;

        _telemetryTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(250)
        };
        _telemetryTimer.Tick += TelemetryTimer_Tick;

        _saveToastTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(2)
        };
        _saveToastTimer.Tick += (_, _) =>
        {
            _saveToastTimer.Stop();
            var fadeOut = new DoubleAnimation(0.0, TimeSpan.FromMilliseconds(250));
            SavedToastBadge.BeginAnimation(OpacityProperty, fadeOut);
        };

        _dragAutoScrollTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(20)
        };
        _dragAutoScrollTimer.Tick += DragAutoScrollTimer_Tick;

        _isLoadingUi = false;
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            FitMainWindowToWorkArea();
            InitializeDisplayWindow();

            UpdateDisplayToggleButtonText();
            LoadInitialData();
            _telemetryTimer.Start();
            _isInitializing = false;
        }
        catch (Exception ex)
        {
            _isInitializing = false;
            AppPaths.LogError("MainWindow.Window_Loaded", ex);
            MessageBox.Show(
                $"Error al inicializar el lienzo de transmisión:\n\n{ex.Message}",
                "Aviso de Inicialización",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }

    private void InitializeDisplayWindow()
    {
        try
        {
            if (_dbService == null || _screenConfig == null)
            {
                throw new InvalidOperationException("La configuración o la base de datos no están inicializadas.");
            }

            if (LivePreviewRectangle == null || LivePreviewBrush == null)
            {
                throw new InvalidOperationException("El lienzo de vista previa en vivo no está disponible.");
            }

            if (_displayWindow == null)
            {
                _displayWindow = new DisplayWindow();
                _displayWindow.CurrentItemChanged += OnDisplayCurrentItemChanged;
                _displayWindow.LastPlayedIndexChanged += OnDisplayLastPlayedIndexChanged;
                _displayWindow.WindowCoordinatesChanged += OnDisplayWindowCoordinatesChanged;
                _displayWindow.ExternalCaptureStopped += OnDisplayExternalCaptureStopped;
            }

            _displayWindow.SetMonitorVisibility(_isDisplayWindowVisible);

            if (!_displayWindow.IsVisible)
            {
                _displayWindow.Show();
            }

            if (_displayWindow.CanvasVisual == null)
            {
                throw new InvalidOperationException("CanvasVisual de DisplayWindow es nulo.");
            }

            LivePreviewBrush.Visual = _displayWindow.CanvasVisual;
        }
        catch (Exception ex)
        {
            AppPaths.LogError("MainWindow.InitializeDisplayWindow", ex);
            throw;
        }
    }

    private (double DpiX, double DpiY) GetWindowDpiScale()
    {
        try
        {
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

    private void FitMainWindowToWorkArea()
    {
        if (_isCompactMode)
        {
            return;
        }

        Rect workArea = SystemParameters.WorkArea;
        (double dpiX, double _) = GetWindowDpiScale();

        double ledLeftDiu = _screenConfig.StartX / dpiX;
        double ledWidthDiu = Math.Max(100, _screenConfig.Width > 0 ? _screenConfig.Width : ScreenConfig.OfficialUdesWidth) / dpiX;
        double ledRightDiu = ledLeftDiu + ledWidthDiu;

        bool isLedOnPrimaryLeft =
            _screenConfig.StartX >= -20 &&
            _screenConfig.StartX < 100 &&
            _screenConfig.Width <= 420 &&
            ledLeftDiu < workArea.Left + 150.0;

        if (isLedOnPrimaryLeft)
        {
            double freeLeft = Math.Max(workArea.Left, ledRightDiu + 6.0);
            double availableRightWidth = workArea.Right - freeLeft - 4.0;
            if (availableRightWidth >= MinWidth)
            {
                Left = freeLeft;
                Top = workArea.Top + 4.0;
                Width = Math.Min(920.0, availableRightWidth);
                Height = Math.Max(MinHeight, workArea.Height - 8.0);
                return;
            }
        }

        double targetW = Math.Max(MinWidth, Math.Min(980.0, workArea.Width - 36.0));
        double targetH = Math.Max(MinHeight, Math.Min(680.0, workArea.Height - 36.0));
        Width = targetW;
        Height = targetH;
        Left = Math.Max(workArea.Left, workArea.Left + (workArea.Width - targetW) / 2.0);
        Top = Math.Max(workArea.Top, workArea.Top + (workArea.Height - targetH) / 2.0);
    }

    private void LoadInitialData()
    {
        _isLoadingUi = true;
        try
        {
            int preservedLastPlayedIndex = Math.Max(0, _screenConfig.LastPlayedIndex);

            MediaItems.Clear();
            bool showZone = IsSplitLayout;
            foreach (var item in _dbService.GetMediaItems())
            {
                item.RefreshDiskStatus();
                item.ShowZoneSelector = showZone;
                MediaItems.Add(item);
            }

            if (_screenConfig.MediaRetentionDays > 0)
            {
                MediaRetentionService.ApplyRetentionPolicy(_screenConfig.MediaRetentionDays, MediaItems, _dbService);
                foreach (var item in MediaItems)
                {
                    item.RefreshDiskStatus();
                }
            }

            _screenConfig.LastPlayedIndex = preservedLastPlayedIndex;
            _displayWindow?.ApplyScreenConfig(_screenConfig, _isDisplayWindowVisible);
            _displayWindow?.UpdatePlaylist(MediaItems, restartIfEmptyOrSingle: true, initialStartIndex: preservedLastPlayedIndex);

            RefreshTopBarStatus();
            RefreshEmptyHint();
            UpdateTelemetryPanel();
            UpdatePreviewZoneButtons();
        }
        finally
        {
            _isLoadingUi = false;
        }
    }

    private void OnDisplayLastPlayedIndexChanged(int index)
    {
        if (_isLoadingUi)
        {
            return;
        }

        if (_screenConfig.IsPaused)
        {
            return;
        }

        int normalized = Math.Max(0, index);
        if (_screenConfig.LastPlayedIndex == normalized)
        {
            return;
        }

        _screenConfig.LastPlayedIndex = normalized;
        _dbService.SaveLastPlayedIndex(normalized);
    }

    private void OnDisplayWindowCoordinatesChanged(int newX, int newY)
    {
        Dispatcher.Invoke(() =>
        {
            _screenConfig.StartX = newX;
            _screenConfig.StartY = newY;
            _dbService.SaveScreenConfig(_screenConfig);
            FlashAutoSaveIndicator();
        });
    }

    private void OnDisplayExternalCaptureStopped()
    {
        Dispatcher.Invoke(() =>
        {
            BtnStopExternalCapture.Visibility = Visibility.Collapsed;
            RefreshTopBarStatus();
            UpdateTelemetryPanel();
            UpdatePreviewZoneButtons();
        });
    }

    private void OnDisplayCurrentItemChanged(MediaItem? current, string appliedTransition)
    {
        Dispatcher.Invoke(() =>
        {
            if (_screenConfig.IsPaused)
            {
                TxtCurrentPlaying.Text = "En pausa institucional";
                TxtPreviewFileName.Text = "Pantalla Negra / Pausa";
            }
            else if (_displayWindow?.IsLiveCapturing == true)
            {
                if (_displayWindow.IsZone1Capturing && _displayWindow.IsZone2Capturing)
                {
                    TxtCurrentPlaying.Text = $"Doble vivo: {_displayWindow.CapturedProcessZone1} (Z1) | {_displayWindow.CapturedProcessZone2} (Z2)";
                    TxtPreviewFileName.Text = $"{_displayWindow.CapturedProcessZone1} + {_displayWindow.CapturedProcessZone2}";
                }
                else if (_displayWindow.IsFullScreenCapturing)
                {
                    TxtCurrentPlaying.Text = $"Programa externo en vivo: {_displayWindow.CapturedProcessZone1}";
                    TxtPreviewFileName.Text = _displayWindow.CapturedProcessZone1;
                }
                else if (_displayWindow.IsZone1Capturing)
                {
                    TxtCurrentPlaying.Text = $"Programa externo en Zona 1 (50%): {_displayWindow.CapturedProcessZone1}";
                    TxtPreviewFileName.Text = _displayWindow.CapturedProcessZone1;
                }
                else
                {
                    TxtCurrentPlaying.Text = $"Programa externo en Zona 2 (50%): {_displayWindow.CapturedProcessZone2}";
                    TxtPreviewFileName.Text = _displayWindow.CapturedProcessZone2;
                }
            }
            else if (current == null)
            {
                TxtCurrentPlaying.Text = "Sin elementos activos";
                TxtPreviewFileName.Text = "Sin elementos";
            }
            else
            {
                TxtCurrentPlaying.Text = $"Reproduciendo ahora: #{current.DisplayOrder} {current.FileName}";
                TxtPreviewFileName.Text = current.FileName;
            }

            UpdateTelemetryPanel();
        });
    }

    private void TelemetryTimer_Tick(object? sender, EventArgs e)
    {
        UpdateTelemetryPanel();
    }

    private void UpdateTelemetryPanel()
    {
        if (_displayWindow == null)
        {
            return;
        }

        var telemetry = _displayWindow.GetTelemetry();

        if (telemetry.IsPaused)
        {
            TxtPreviewFileName.Text = "Pantalla Negra / Pausa";
            TxtPreviewPosition.Text = $"En Pausa ({telemetry.TotalItems})";
            TxtAppliedTransition.Text = telemetry.AppliedTransitionText;
            PlaybackProgressBar.Value = 0;
            TxtCountdownTimer.Text = telemetry.StatusTimerText;
            return;
        }

        if (telemetry.IsLiveCapturing)
        {
            TxtPreviewFileName.Text = telemetry.LiveCaptureProcess;
            TxtPreviewPosition.Text = (_displayWindow.IsZone1Capturing && _displayWindow.IsZone2Capturing)
                ? "Z1 + Z2"
                : (_displayWindow.IsFullScreenCapturing
                    ? "EN VIVO"
                    : $"ZONA {(_displayWindow.IsZone2Capturing ? 2 : 1)}");
            TxtAppliedTransition.Text = telemetry.AppliedTransitionText;
            PlaybackProgressBar.Value = 100;
            TxtCountdownTimer.Text = telemetry.StatusTimerText;
            UpdateExternalCapturePanel();
            return;
        }

        UpdateExternalCapturePanel();

        if (telemetry.CurrentItem == null)
        {
            TxtPreviewFileName.Text = "Sin elementos activos";
            TxtPreviewPosition.Text = "#0/0";
            TxtAppliedTransition.Text = telemetry.AppliedTransitionText;
            PlaybackProgressBar.Value = 0;
            TxtCountdownTimer.Text = telemetry.StatusTimerText;
            return;
        }

        TxtPreviewFileName.Text = telemetry.CurrentItem.FileName;
        TxtPreviewPosition.Text = $"#{telemetry.CurrentIndexOneBased}/{telemetry.TotalItems}";
        TxtAppliedTransition.Text = telemetry.AppliedTransitionText;
        PlaybackProgressBar.Value = telemetry.ProgressPercentage;
        TxtCountdownTimer.Text = telemetry.StatusTimerText;
    }

    private void RefreshTopBarStatus()
    {
        if (!string.IsNullOrWhiteSpace(_screenConfig.PauseImagePath) && File.Exists(_screenConfig.PauseImagePath))
        {
            TxtPauseBgInfo.Text = $"Fondo de pausa: {Path.GetFileName(_screenConfig.PauseImagePath)}";
        }
        else
        {
            TxtPauseBgInfo.Text = "Fondo de pausa: Pantalla Negra Pura (#000000)";
        }

        if (_screenConfig.IsPaused)
        {
            TxtLiveStatus.Text = "EN PAUSA INSTITUCIONAL";
            TxtLiveStatus.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#CEA284"));
            StatusBadgeBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0B2545"));
            StatusBadgeBorder.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#CEA284"));

            BtnTogglePause.Content = "Reanudar Transmisión";
            BtnTogglePause.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#014C97"));
            BtnTogglePause.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#CEA284"));
            TxtCurrentPlaying.Text = "En pausa institucional";
        }
        else if (_displayWindow?.IsLiveCapturing == true)
        {
            TxtLiveStatus.Text = "TRANSMITIENDO EN VIVO";
            TxtLiveStatus.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFFFFF"));
            StatusBadgeBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0B2545"));
            StatusBadgeBorder.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#CEA284"));

            BtnTogglePause.Content = "Pausar Transmisión";
            BtnTogglePause.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0B2545"));
            BtnTogglePause.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#CEA284"));
        }
        else
        {
            TxtLiveStatus.Text = "TRANSMITIENDO EN VIVO";
            TxtLiveStatus.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFFFFF"));
            StatusBadgeBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0B2545"));
            StatusBadgeBorder.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#CEA284"));

            BtnTogglePause.Content = "Pausar Transmisión";
            BtnTogglePause.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0B2545"));
            BtnTogglePause.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#CEA284"));
        }

        BtnStopExternalCapture.Visibility = _displayWindow?.IsLiveCapturing == true
            ? Visibility.Visible
            : Visibility.Collapsed;

        UpdateTelemetryPanel();
        UpdatePreviewZoneButtons();
        UpdateExternalCapturePanel();
    }

    private void RefreshEmptyHint()
    {
        EmptyListHint.Visibility = MediaItems.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void UpdateDisplayToggleButtonText()
    {
        BtnToggleDisplayWindow.Content = _isDisplayWindowVisible
            ? "Ocultar Ventana LED"
            : "Mostrar Ventana LED";
    }

    private void BtnAddMedia_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Seleccionar Imágenes, GIFs o Videos para la Pantalla Institucional",
            Filter = "Archivos Multimedia (*.jpg;*.jpeg;*.png;*.gif;*.mp4)|*.jpg;*.jpeg;*.png;*.gif;*.mp4|Imágenes y GIF (*.jpg;*.jpeg;*.png;*.gif)|*.jpg;*.jpeg;*.png;*.gif|Videos (*.mp4)|*.mp4",
            Multiselect = true
        };

        if (dialog.ShowDialog(this) == true)
        {
            AddFilesToPlaylist(dialog.FileNames);
        }
    }

    private void AddFilesToPlaylist(IEnumerable<string> filePaths)
    {
        bool wasEmpty = MediaItems.Count == 0;
        int anchorIdx = _selectedInsertAnchorItem != null ? MediaItems.IndexOf(_selectedInsertAnchorItem) : -1;
        int insertAt = anchorIdx >= 0 ? anchorIdx + 1 : -1;
        int addedCount = 0;

        foreach (var path in filePaths)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            {
                continue;
            }

            var ext = Path.GetExtension(path);
            if (!SupportedExtensions.Contains(ext))
            {
                continue;
            }

            string finalPath = EnsureLocalMediaCopyIfEnabled(path);
            var added = _dbService.AddMediaItem(finalPath, _screenConfig.DefaultStretchMode, _screenConfig.DefaultDurationSeconds, screenZone: 1);
            added.ShowZoneSelector = IsSplitLayout;

            if (insertAt >= 0 && insertAt <= MediaItems.Count)
            {
                MediaItems.Insert(insertAt, added);
                insertAt++;
            }
            else
            {
                MediaItems.Add(added);
            }

            addedCount++;
        }

        if (addedCount > 0)
        {
            if (anchorIdx >= 0)
            {
                for (int i = 0; i < MediaItems.Count; i++)
                {
                    MediaItems[i].DisplayOrder = i + 1;
                }

                if (!wasEmpty && (anchorIdx + 1) <= _screenConfig.LastPlayedIndex)
                {
                    _screenConfig.LastPlayedIndex += addedCount;
                    _dbService.SaveLastPlayedIndex(_screenConfig.LastPlayedIndex);
                }

                _dbService.SavePlaylist(MediaItems);
            }

            RefreshEmptyHint();
            RefreshInsertAnchorBanner();
            _displayWindow?.UpdatePlaylist(MediaItems, restartIfEmptyOrSingle: wasEmpty);
            UpdateTelemetryPanel();
            FlashAutoSaveIndicator();
        }
    }

    private void SelectInsertAnchor(MediaItem? item)
    {
        if (_selectedInsertAnchorItem != null && !ReferenceEquals(_selectedInsertAnchorItem, item))
        {
            _selectedInsertAnchorItem.IsInsertAnchorSelected = false;
        }

        _selectedInsertAnchorItem = item;
        if (_selectedInsertAnchorItem != null)
        {
            _selectedInsertAnchorItem.IsInsertAnchorSelected = true;
        }

        RefreshInsertAnchorBanner();
    }

    private void RefreshInsertAnchorBanner()
    {
        if (InsertAnchorBanner == null || TxtInsertAnchorInfo == null)
        {
            return;
        }

        if (_selectedInsertAnchorItem != null && !MediaItems.Contains(_selectedInsertAnchorItem))
        {
            _selectedInsertAnchorItem.IsInsertAnchorSelected = false;
            _selectedInsertAnchorItem = null;
        }

        if (_selectedInsertAnchorItem == null)
        {
            InsertAnchorBanner.Visibility = Visibility.Collapsed;
            return;
        }

        TxtInsertAnchorInfo.Text = $"Los archivos nuevos se insertarán debajo de: #{_selectedInsertAnchorItem.DisplayOrder} {_selectedInsertAnchorItem.FileName}";
        InsertAnchorBanner.Visibility = Visibility.Visible;
    }

    private void BtnClearInsertAnchor_Click(object sender, RoutedEventArgs e)
    {
        SelectInsertAnchor(null);
    }

    private string EnsureLocalMediaCopyIfEnabled(string sourcePath)
    {
        if (!_screenConfig.AutoCopyMedia)
        {
            return sourcePath;
        }

        try
        {
            AppPaths.EnsureDirectories();
            string mediaDir = AppPaths.MediaDirectory;
            Directory.CreateDirectory(mediaDir);

            string fullSource = Path.GetFullPath(sourcePath);
            string fullMediaDir = Path.GetFullPath(mediaDir);

            if (fullSource.StartsWith(fullMediaDir, StringComparison.OrdinalIgnoreCase))
            {
                return fullSource;
            }

            string baseName = Path.GetFileNameWithoutExtension(sourcePath);
            string ext = Path.GetExtension(sourcePath);
            string candidatePath = Path.Combine(mediaDir, baseName + ext);

            if (File.Exists(candidatePath))
            {
                var srcInfo = new FileInfo(fullSource);
                var dstInfo = new FileInfo(candidatePath);

                if (srcInfo.Length == dstInfo.Length &&
                    Math.Abs((srcInfo.LastWriteTimeUtc - dstInfo.LastWriteTimeUtc).TotalSeconds) < 2)
                {
                    return candidatePath;
                }

                int suffix = 1;
                while (File.Exists(candidatePath))
                {
                    candidatePath = Path.Combine(mediaDir, $"{baseName}_{suffix}{ext}");
                    suffix++;
                }
            }

            File.Copy(fullSource, candidatePath, overwrite: false);
            return candidatePath;
        }
        catch
        {
            return sourcePath;
        }
    }

    public void TogglePauseFromTray()
    {
        TogglePauseState();
    }

    private void BtnTogglePause_Click(object sender, RoutedEventArgs e)
    {
        TogglePauseState();
    }

    private void TogglePauseState()
    {
        if (!IsLoaded || _dbService == null) return;
        bool nextPaused = !_screenConfig.IsPaused;

        if (nextPaused && _isCompactMode)
        {
            ApplyCompactState(false);
        }

        _screenConfig.IsPaused = nextPaused;
        _dbService.SaveScreenConfig(_screenConfig);
        _displayWindow?.SetPaused(_screenConfig.IsPaused, _screenConfig.PauseImagePath);
        _displayWindow?.SetMonitorVisibility(_isDisplayWindowVisible);
        RefreshTopBarStatus();

        if (!_screenConfig.IsPaused && _screenConfig.AutoCompactOnPlay)
        {
            ApplyCompactState(true);
        }

        FlashAutoSaveIndicator();
    }

    private void BtnToggleCompactMode_Click(object sender, RoutedEventArgs e)
    {
        bool nextCompact = !_isCompactMode;
        ApplyCompactState(nextCompact);
        if (!nextCompact)
        {
            RefreshTopBarStatus();
        }
    }

    private void ApplyCompactState(bool isCompact)
    {
        _isCompactMode = isCompact;

        if (isCompact)
        {
            if (this.WindowState == WindowState.Maximized)
            {
                this.WindowState = WindowState.Normal;
            }

            MainContentGrid.Visibility = Visibility.Collapsed;
            FooterBar.Visibility = Visibility.Collapsed;
            this.ResizeMode = ResizeMode.NoResize;
            this.MinHeight = 205;
            this.MaxHeight = 205;
            this.Height = 205;
            BtnToggleCompactMode.Content = "Expandir Panel";
        }
        else
        {
            this.MaxHeight = double.PositiveInfinity;
            this.MinHeight = 420;
            this.ResizeMode = ResizeMode.CanResize;
            MainContentGrid.Visibility = Visibility.Visible;
            FooterBar.Visibility = Visibility.Visible;
            BtnToggleCompactMode.Content = "Contraer Panel";
            FitMainWindowToWorkArea();
        }
    }

    private void BtnToggleDisplayWindow_Click(object sender, RoutedEventArgs e)
    {
        if (_displayWindow == null) return;

        _isDisplayWindowVisible = !_isDisplayWindowVisible;
        _displayWindow.SetMonitorVisibility(_isDisplayWindowVisible);
        UpdateDisplayToggleButtonText();
    }

    private void BtnPrevious_Click(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded || _dbService == null) return;
        if (_screenConfig.IsPaused)
        {
            MessageBox.Show(
                "La transmisión está en pausa. Presione 'Reanudar Transmisión' para cambiar de anuncio.",
                "Transmisión en Pausa",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            return;
        }

        if (_displayWindow?.IsLiveCapturing == true && _displayWindow.IsFullScreenCapturing)
        {
            MessageBox.Show(
                "Actualmente se proyecta un programa externo. Pulse 'Detener Transmisión Externa' para volver al carrusel.",
                "Transmisión Externa Activa",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            return;
        }

        _displayWindow?.PlayPrevious();
        UpdateTelemetryPanel();
    }

    private void BtnSkipNext_Click(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded || _dbService == null) return;
        if (_screenConfig.IsPaused)
        {
            MessageBox.Show(
                "La transmisión está en pausa. Presione 'Reanudar Transmisión' para avanzar entre anuncios.",
                "Transmisión en Pausa",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            return;
        }

        if (_displayWindow?.IsLiveCapturing == true && _displayWindow.IsFullScreenCapturing)
        {
            MessageBox.Show(
                "Actualmente se proyecta un programa externo. Pulse 'Detener Transmisión Externa' para volver al carrusel.",
                "Transmisión Externa Activa",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            return;
        }

        _displayWindow?.NextItem();
        UpdateTelemetryPanel();
    }

    private bool? ShowModalSafely(Window modal)
    {
        _displayWindow?.SetTemporaryBehindModals(true);
        try
        {
            return modal.ShowDialog();
        }
        finally
        {
            _displayWindow?.SetTemporaryBehindModals(false);
        }
    }

    private int GetSuggestedCaptureZone()
    {
        if (_displayWindow != null && _displayWindow.IsLiveCapturing)
        {
            if (_displayWindow.IsZone1Capturing && _displayWindow.IsZone2Capturing)
            {
                return 1;
            }
            if (_displayWindow.IsZone1Capturing)
            {
                return _displayWindow.IsFullScreenCapturing ? 0 : 2;
            }
            if (_displayWindow.IsZone2Capturing)
            {
                return 1;
            }
        }

        return IsSplitLayout ? 1 : 0;
    }

    private void BtnCaptureProgram_Click(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded || _displayWindow == null) return;

        int initialZone = GetSuggestedCaptureZone();
        var modal = new WindowPickerModal(initialZone)
        {
            Owner = this
        };

        if (ShowModalSafely(modal) == true && modal.SelectedWindow != null)
        {
            ActivateExternalWindowCapture(modal.SelectedWindow, modal.SelectedTargetZone);
        }
    }

    private void BtnSavedShortcuts_Click(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded || _displayWindow == null) return;

        int initialZone = GetSuggestedCaptureZone();
        var modal = new SavedShortcutsModal(_dbService, onSavedCallback: FlashAutoSaveIndicator, initialTargetZone: initialZone)
        {
            Owner = this
        };

        if (ShowModalSafely(modal) == true && modal.SelectedWindowToProject != null)
        {
            ActivateExternalWindowCapture(modal.SelectedWindowToProject, modal.SelectedTargetZone);
        }
    }

    private void ActivateExternalWindowCapture(ExternalWindowInfo windowInfo, int targetZone = 0)
    {
        if (_displayWindow == null) return;

        string prevLayout = DatabaseService.NormalizeLayoutMode(_screenConfig.LayoutMode);
        string nextLayout = prevLayout;
        if (targetZone is 1 or 2 && prevLayout == "Full")
        {
            nextLayout = "SplitVertical";
        }
        else if (targetZone == 0 && prevLayout != "Full")
        {
            nextLayout = "Full";
        }

        bool layoutChanged = !string.Equals(prevLayout, nextLayout, StringComparison.OrdinalIgnoreCase);
        if (layoutChanged)
        {
            _isLoadingUi = true;
            try
            {
                _screenConfig.LayoutMode = nextLayout;
                if (!IsSplitLayout && (_bulkSelectionMode == BulkSelectionMode.AssignZone1 || _bulkSelectionMode == BulkSelectionMode.AssignZone2))
                {
                    ExitBulkSelectionMode();
                }

                CmbLayoutMode.SelectedValue = nextLayout;
                SyncMediaItemsZoneSelectorVisibility();
                OnPropertyChanged(nameof(IsSplitLayout));
                OnPropertyChanged(nameof(IsSplitHorizontal));
                OnPropertyChanged(nameof(SplitZone1PreviewLabel));
                OnPropertyChanged(nameof(SplitZone2PreviewLabel));
            }
            finally
            {
                _isLoadingUi = false;
            }
        }

        _screenConfig.IsPaused = false;
        _screenConfig.LastCapturedProcess = windowInfo.ProcessName;
        _screenConfig.LastCapturedTitle = windowInfo.WindowTitle;
        _dbService.SaveScreenConfig(_screenConfig);

        _displayWindow.StartExternalWindowCapture(
            windowInfo.Handle,
            windowInfo.ProcessName,
            windowInfo.WindowTitle,
            targetZone);

        RefreshTopBarStatus();

        if (_screenConfig.AutoCompactOnPlay)
        {
            ApplyCompactState(true);
        }

        FlashAutoSaveIndicator();
    }

    private void BtnStopExternalCapture_Click(object sender, RoutedEventArgs e)
    {
        if (_displayWindow == null) return;

        _displayWindow.StopExternalWindowCapture(resumePlaylist: true);
        RefreshTopBarStatus();
        UpdateTelemetryPanel();
    }

    private void BtnStopZone1_Click(object sender, RoutedEventArgs e)
    {
        if (_displayWindow == null) return;

        _displayWindow.StopExternalWindowCaptureZone(1, resumePlaylist: true);
        RefreshTopBarStatus();
        UpdateTelemetryPanel();
    }

    private void BtnStopZone2_Click(object sender, RoutedEventArgs e)
    {
        if (_displayWindow == null) return;

        _displayWindow.StopExternalWindowCaptureZone(2, resumePlaylist: true);
        RefreshTopBarStatus();
        UpdateTelemetryPanel();
    }

    private void BtnToggleHideZone1_Click(object sender, RoutedEventArgs e)
    {
        if (_displayWindow == null || !_displayWindow.IsZone1Capturing) return;

        IntPtr hwnd = _displayWindow.CapturedHwndZone1;
        if (WindowCaptureService.IsWindowHiddenOffScreen(hwnd))
        {
            WindowCaptureService.RestoreHiddenWindow(hwnd);
        }
        else
        {
            WindowCaptureService.HideWindowOffScreen(hwnd);
        }

        UpdateExternalCapturePanel();
    }

    private void BtnToggleHideZone2_Click(object sender, RoutedEventArgs e)
    {
        if (_displayWindow == null || !_displayWindow.IsZone2Capturing) return;

        IntPtr hwnd = _displayWindow.CapturedHwndZone2;
        if (WindowCaptureService.IsWindowHiddenOffScreen(hwnd))
        {
            WindowCaptureService.RestoreHiddenWindow(hwnd);
        }
        else
        {
            WindowCaptureService.HideWindowOffScreen(hwnd);
        }

        UpdateExternalCapturePanel();
    }

    private void BtnSwapExternalZones_Click(object sender, RoutedEventArgs e)
    {
        if (_displayWindow == null || !_displayWindow.IsLiveCapturing) return;

        _displayWindow.SwapExternalCaptureZones();
        UpdatePreviewZoneButtons();
        RefreshTopBarStatus();
        UpdateTelemetryPanel();
    }

    private void UpdateExternalCapturePanel()
    {
        if (ExternalCaptureControlPanel == null || Zone1CaptureCard == null || Zone2CaptureCard == null ||
            MinimizedWindowWarningBanner == null || BtnSwapExternalZones == null)
        {
            return;
        }

        if (_displayWindow == null || !_displayWindow.IsLiveCapturing)
        {
            ExternalCaptureControlPanel.Visibility = Visibility.Collapsed;
            Zone1CaptureCard.Visibility = Visibility.Collapsed;
            Zone2CaptureCard.Visibility = Visibility.Collapsed;
            MinimizedWindowWarningBanner.Visibility = Visibility.Collapsed;
            BtnSwapExternalZones.Visibility = Visibility.Collapsed;
            return;
        }

        ExternalCaptureControlPanel.Visibility = Visibility.Visible;

        bool z1Active = _displayWindow.IsZone1Capturing;
        bool z2Active = _displayWindow.IsZone2Capturing;
        bool anyMinimized = false;

        if (z1Active)
        {
            Zone1CaptureCard.Visibility = Visibility.Visible;
            TxtZone1CaptureLabel.Text = _displayWindow.IsFullScreenCapturing
                ? $"En vivo: {_displayWindow.CapturedProcessZone1}"
                : $"Zona 1: {_displayWindow.CapturedProcessZone1}";
            bool hidden1 = WindowCaptureService.IsWindowHiddenOffScreen(_displayWindow.CapturedHwndZone1);
            BtnToggleHideZone1.Content = hidden1 ? "Traer Ventana" : "Ocultar Ventana";
            if (WindowCaptureService.IsWindowMinimized(_displayWindow.CapturedHwndZone1))
            {
                anyMinimized = true;
            }
        }
        else
        {
            Zone1CaptureCard.Visibility = Visibility.Collapsed;
        }

        if (z2Active)
        {
            Zone2CaptureCard.Visibility = Visibility.Visible;
            TxtZone2CaptureLabel.Text = $"Zona 2: {_displayWindow.CapturedProcessZone2}";
            bool hidden2 = WindowCaptureService.IsWindowHiddenOffScreen(_displayWindow.CapturedHwndZone2);
            BtnToggleHideZone2.Content = hidden2 ? "Traer Ventana" : "Ocultar Ventana";
            if (WindowCaptureService.IsWindowMinimized(_displayWindow.CapturedHwndZone2))
            {
                anyMinimized = true;
            }
        }
        else
        {
            Zone2CaptureCard.Visibility = Visibility.Collapsed;
        }

        BtnSwapExternalZones.Visibility = (IsSplitLayout && (z1Active || z2Active))
            ? Visibility.Visible
            : Visibility.Collapsed;

        MinimizedWindowWarningBanner.Visibility = anyMinimized ? Visibility.Visible : Visibility.Collapsed;
    }

    private void BtnPlayNow_Click(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded || _dbService == null) return;
        if (sender is Button btn && btn.Tag is MediaItem item)
        {
            if (_screenConfig.IsPaused)
            {
                _screenConfig.IsPaused = false;
                _dbService.SaveScreenConfig(_screenConfig);
            }

            _displayWindow?.PlaySpecificItem(item);
            RefreshTopBarStatus();
            UpdateTelemetryPanel();
        }
    }

    private void CmbLayoutMode_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitializing || _isLoadingUi || !IsLoaded || _dbService == null) return;
        if (CmbLayoutMode.SelectedValue is string mode && !string.IsNullOrWhiteSpace(mode))
        {
            _screenConfig.LayoutMode = DatabaseService.NormalizeLayoutMode(mode);
            if (!IsSplitLayout && (_bulkSelectionMode == BulkSelectionMode.AssignZone1 || _bulkSelectionMode == BulkSelectionMode.AssignZone2))
            {
                ExitBulkSelectionMode();
            }

            SyncMediaItemsZoneSelectorVisibility();
            OnPropertyChanged(nameof(IsSplitLayout));
            OnPropertyChanged(nameof(IsSplitHorizontal));
            OnPropertyChanged(nameof(SplitZone1PreviewLabel));
            OnPropertyChanged(nameof(SplitZone2PreviewLabel));
            _dbService.SaveScreenConfig(_screenConfig);
            _displayWindow?.SetLayoutMode(_screenConfig.LayoutMode);
            UpdateTelemetryPanel();
            UpdatePreviewZoneButtons();
            UpdateExternalCapturePanel();
            FlashAutoSaveIndicator();
        }
    }

    private void SyncMediaItemsZoneSelectorVisibility()
    {
        bool showZone = IsSplitLayout;
        foreach (var item in MediaItems)
        {
            item.ShowZoneSelector = showZone;
        }
    }

    private void CmbTransitionSpeed_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitializing || _isLoadingUi || !IsLoaded || _dbService == null) return;
        if (CmbTransitionSpeed.SelectedValue is int speedMs)
        {
            _screenConfig.TransitionSpeedMs = speedMs;
            _dbService.SaveScreenConfig(_screenConfig);
            _displayWindow?.SetTransitionSpeed(speedMs);
            FlashAutoSaveIndicator();
        }
    }

    private void ChkMuteVideos_Changed(object sender, RoutedEventArgs e)
    {
        if (_isInitializing || _isLoadingUi || !IsLoaded || _dbService == null) return;
        bool mute = ChkMuteVideos.IsChecked == true;
        _screenConfig.MuteVideos = mute;
        _dbService.SaveScreenConfig(_screenConfig);
        _displayWindow?.SetMuteVideos(mute);
        FlashAutoSaveIndicator();
    }

    private void BtnApplyGlobalDuration_Click(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded || _dbService == null) return;
        if (!int.TryParse(TxtGlobalDuration.Text, out int seconds) || seconds < 1)
        {
            MessageBox.Show(
                "Ingrese un tiempo en segundos válido (mínimo 1 segundo).",
                "Tiempo Inválido",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            TxtGlobalDuration.Text = (_screenConfig.DefaultDurationSeconds < 1 ? 200 : _screenConfig.DefaultDurationSeconds).ToString();
            return;
        }

        ApplyGlobalDurationToAll(seconds);
    }

    private void BtnApplyGlobalStretch_Click(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded || _dbService == null) return;
        string stretch = CmbGlobalStretchMode.SelectedValue as string ?? "Fill";
        ApplyGlobalStretchToAll(stretch);
    }

    private void ApplyGlobalDurationToAll(int seconds)
    {
        _isLoadingUi = true;
        try
        {
            _screenConfig.DefaultDurationSeconds = seconds;
            TxtGlobalDuration.Text = seconds.ToString();

            foreach (var item in MediaItems)
            {
                item.DurationSeconds = seconds;
            }

            _dbService.SaveScreenConfig(_screenConfig);
            _dbService.SavePlaylist(MediaItems);
            _displayWindow?.UpdatePlaylist(MediaItems);
            UpdateTelemetryPanel();
            FlashAutoSaveIndicator();
        }
        finally
        {
            _isLoadingUi = false;
        }
    }

    private void ApplyGlobalStretchToAll(string stretch)
    {
        _isLoadingUi = true;
        try
        {
            string normalized = string.IsNullOrWhiteSpace(stretch) ? "Fill" : stretch;
            _screenConfig.DefaultStretchMode = normalized;
            CmbGlobalStretchMode.SelectedValue = normalized;

            foreach (var item in MediaItems)
            {
                item.StretchMode = normalized;
                _displayWindow?.UpdateCurrentItemStretch(item);
            }

            _dbService.SaveScreenConfig(_screenConfig);
            _dbService.SavePlaylist(MediaItems);
            _displayWindow?.UpdatePlaylist(MediaItems);
            UpdateTelemetryPanel();
            FlashAutoSaveIndicator();
        }
        finally
        {
            _isLoadingUi = false;
        }
    }

    private void BtnScreenArea_Click(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded || _dbService == null) return;
        var modal = new ScreenConfigModal(
            _screenConfig,
            onApplyGlobalDuration: ApplyGlobalDurationToAll,
            onApplyGlobalStretch: ApplyGlobalStretchToAll,
            currentCaptureFps: _displayWindow?.CaptureFps ?? 60,
            onCaptureFpsChanged: fps => _displayWindow?.SetCaptureFps(fps))
        {
            Owner = this
        };

        if (ShowModalSafely(modal) == true)
        {
            _screenConfig.StartX = modal.Config.StartX;
            _screenConfig.StartY = modal.Config.StartY;
            _screenConfig.Width = modal.Config.Width;
            _screenConfig.Height = modal.Config.Height;
            _screenConfig.LockScreenArea = modal.Config.LockScreenArea;
            _screenConfig.DefaultDurationSeconds = modal.Config.DefaultDurationSeconds;
            _screenConfig.DefaultStretchMode = modal.Config.DefaultStretchMode;
            _screenConfig.StartDisplayHidden = modal.Config.StartDisplayHidden;

            TxtGlobalDuration.Text = _screenConfig.DefaultDurationSeconds.ToString();
            CmbGlobalStretchMode.SelectedValue = _screenConfig.DefaultStretchMode;

            _dbService.SaveScreenConfig(_screenConfig);
            _displayWindow?.SetCaptureFps(modal.SelectedCaptureFps);
            _displayWindow?.ApplyScreenConfig(_screenConfig, _isDisplayWindowVisible);
            FitMainWindowToWorkArea();
            RefreshTopBarStatus();
            FlashAutoSaveIndicator();
        }
    }

    private void BtnSettings_Click(object sender, RoutedEventArgs e)
    {
        if (_isInitializing || !IsLoaded || _dbService == null) return;

        var modal = new SettingsModal(
            _screenConfig,
            currentCaptureFps: _displayWindow?.CaptureFps ?? 60,
            onCleanExpiredNow: RunManualRetentionCleanup)
        {
            Owner = this
        };

        if (ShowModalSafely(modal) == true)
        {
            _screenConfig.MediaRetentionDays = modal.SelectedRetentionDays;
            _screenConfig.AutoCompactOnPlay = modal.AutoCompactOnPlay;
            _screenConfig.SoftwareRenderMode = modal.SoftwareRenderMode;
            _dbService.SaveScreenConfig(_screenConfig);
            App.ApplyRenderMode(_screenConfig.SoftwareRenderMode);
            _displayWindow?.SetCaptureFps(modal.SelectedCaptureFps);
            FlashAutoSaveIndicator();
        }
    }

    private MediaRetentionResult RunManualRetentionCleanup(int retentionDays)
    {
        var result = MediaRetentionService.ApplyRetentionPolicy(
            retentionDays,
            MediaItems,
            _dbService,
            beforeFileDelete: () =>
            {
                _displayWindow?.UpdatePlaylist(MediaItems, restartIfEmptyOrSingle: true);
            });

        if (result.RemovedPlaylistItems > 0 || result.DeletedFilesCount > 0)
        {
            RefreshEmptyHint();
            _displayWindow?.UpdatePlaylist(MediaItems, restartIfEmptyOrSingle: MediaItems.Count <= 1);
            UpdateTelemetryPanel();
            FlashAutoSaveIndicator();
        }

        return result;
    }

    private void BtnConfigurePauseBg_Click(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded || _dbService == null) return;

        string prevPausePath = _screenConfig.PauseImagePath;
        string prevPauseStretch = _screenConfig.PauseStretchMode;
        string prevLogoPath = _screenConfig.CustomTransitionLogoPath;

        var modal = new PauseConfigModal(
            _screenConfig,
            copyLocalMediaFunc: EnsureLocalMediaCopyIfEnabled,
            onLivePreviewChanged: (pausePath, pauseStretch, logoPath) =>
            {
                _displayWindow?.UpdatePauseAndLogoConfig(_screenConfig.IsPaused, pausePath, pauseStretch, logoPath);
            })
        {
            Owner = this
        };

        if (ShowModalSafely(modal) == true)
        {
            _screenConfig.PauseImagePath = modal.PauseImagePath;
            _screenConfig.PauseStretchMode = modal.PauseStretchMode;
            _screenConfig.CustomTransitionLogoPath = modal.CustomTransitionLogoPath;
            _dbService.SaveScreenConfig(_screenConfig);
            _displayWindow?.UpdatePauseAndLogoConfig(
                _screenConfig.IsPaused,
                _screenConfig.PauseImagePath,
                _screenConfig.PauseStretchMode,
                _screenConfig.CustomTransitionLogoPath);
            RefreshTopBarStatus();
            FlashAutoSaveIndicator();
        }
        else
        {
            _displayWindow?.UpdatePauseAndLogoConfig(
                _screenConfig.IsPaused,
                prevPausePath,
                prevPauseStretch,
                prevLogoPath);
        }
    }

    private void BtnUserManual_Click(object sender, RoutedEventArgs e)
    {
        var modal = new UserManualModal
        {
            Owner = this
        };
        ShowModalSafely(modal);
    }

    private void BtnExitSystem_Click(object sender, RoutedEventArgs e)
    {
        var answer = MessageBox.Show(
            "¿Desea cerrar completamente UDES Display Control y detener la proyección en la pantalla LED?",
            "Confirmar Salida del Sistema",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (answer == MessageBoxResult.Yes && Application.Current is App app)
        {
            PersistCurrentPlaybackPositionOnExit();
            app.RequestFullExit();
        }
    }

    private void BtnCropAdjust_Click(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded || _dbService == null) return;
        if (sender is Button btn && btn.Tag is MediaItem item)
        {
            var modal = new CropAdjustModal(
                item,
                onLiveCropChanged: updatedItem => _displayWindow?.UpdateCurrentItemCrop(updatedItem))
            {
                Owner = this
            };

            if (ShowModalSafely(modal) == true)
            {
                _dbService.UpdateMediaItem(item);
                _dbService.SavePlaylist(MediaItems);
                _displayWindow?.UpdateCurrentItemCrop(item);
                FlashAutoSaveIndicator();
            }
        }
    }

    private void DurationTextBox_LostFocus(object sender, RoutedEventArgs e)
    {
        if (_isInitializing || _isLoadingUi || !IsLoaded || _dbService == null) return;
        if (sender is TextBox tb && tb.DataContext is MediaItem item)
        {
            if (!int.TryParse(tb.Text, out int val) || val < 1)
            {
                item.DurationSeconds = 200;
                tb.Text = "200";
            }
            _dbService.UpdateMediaItem(item);
            _displayWindow?.UpdatePlaylist(MediaItems);
            UpdateTelemetryPanel();
            FlashAutoSaveIndicator();
        }
    }

    private void DurationTextBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && sender is TextBox tb)
        {
            Keyboard.ClearFocus();
            DurationTextBox_LostFocus(tb, new RoutedEventArgs());
        }
    }

    private void TransitionComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitializing || _isLoadingUi || !IsLoaded || _dbService == null) return;
        if (sender is ComboBox cb && cb.DataContext is MediaItem item)
        {
            if (cb.SelectedItem is string selectedTransition && !string.IsNullOrWhiteSpace(selectedTransition))
            {
                item.TransitionType = selectedTransition;
            }

            _dbService.UpdateMediaItem(item);
            _dbService.SavePlaylist(MediaItems);
            _displayWindow?.UpdatePlaylist(MediaItems);

            if (item.IsCurrentlyPlaying)
            {
                _displayWindow?.TriggerTransitionAnimation(item.TransitionType);
                UpdateTelemetryPanel();
            }

            FlashAutoSaveIndicator();
        }
    }

    private void StretchModeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isInitializing || _isLoadingUi || !IsLoaded || _dbService == null) return;
        if (sender is ComboBox cb && cb.DataContext is MediaItem item)
        {
            if (cb.SelectedValue is string selectedStretch && !string.IsNullOrWhiteSpace(selectedStretch))
            {
                item.StretchMode = selectedStretch;
            }

            _displayWindow?.UpdateCurrentItemStretch(item);
            _dbService.UpdateMediaItem(item);
            _dbService.SavePlaylist(MediaItems);
            _displayWindow?.UpdatePlaylist(MediaItems);
            FlashAutoSaveIndicator();
        }
    }

    // ========================================================================
    // SELECCIÓN MÚLTIPLE (ZONAS Y ELIMINACIÓN) + CAMBIO RÁPIDO EN VISTA PREVIA
    // ========================================================================
    private void BtnBulkAssignZone1_Click(object sender, RoutedEventArgs e)
    {
        EnterBulkSelectionMode(BulkSelectionMode.AssignZone1);
    }

    private void BtnBulkAssignZone2_Click(object sender, RoutedEventArgs e)
    {
        EnterBulkSelectionMode(BulkSelectionMode.AssignZone2);
    }

    private void BtnBulkDelete_Click(object sender, RoutedEventArgs e)
    {
        EnterBulkSelectionMode(BulkSelectionMode.Delete);
    }

    private void EnterBulkSelectionMode(BulkSelectionMode mode)
    {
        if (MediaItems.Count == 0)
        {
            MessageBox.Show(
                "No hay archivos en la lista para seleccionar.",
                "Lista Vacía",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            return;
        }

        _bulkSelectionMode = mode;

        foreach (var item in MediaItems)
        {
            item.IsSelectedForBulkAction = mode switch
            {
                BulkSelectionMode.AssignZone1 => item.ScreenZone == 1,
                BulkSelectionMode.AssignZone2 => item.ScreenZone == 2,
                BulkSelectionMode.Delete => true,
                _ => false
            };
        }

        BulkActionsToolbar.Visibility = Visibility.Collapsed;
        BulkSelectionPanel.Visibility = Visibility.Visible;
        BtnBulkToggleAll.Visibility = mode == BulkSelectionMode.Delete ? Visibility.Visible : Visibility.Collapsed;

        OnPropertyChanged(nameof(IsBulkSelectionActive));
        UpdateBulkSelectionBanner();
    }

    private void ExitBulkSelectionMode()
    {
        _bulkSelectionMode = BulkSelectionMode.None;
        foreach (var item in MediaItems)
        {
            item.IsSelectedForBulkAction = false;
        }

        BulkSelectionPanel.Visibility = Visibility.Collapsed;
        BulkActionsToolbar.Visibility = Visibility.Visible;
        BtnBulkToggleAll.Visibility = Visibility.Collapsed;

        OnPropertyChanged(nameof(IsBulkSelectionActive));
    }

    private void UpdateBulkSelectionBanner()
    {
        int selectedCount = MediaItems.Count(x => x.IsSelectedForBulkAction);

        if (_bulkSelectionMode == BulkSelectionMode.AssignZone1)
        {
            TxtBulkPrompt.Text = $"Selecciona los archivos para Zona 1 ({selectedCount} marcados)";
            BtnBulkConfirm.Content = "Confirmar";
            BtnBulkConfirm.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#014C97"));
            BtnBulkConfirm.BorderBrush = BtnBulkConfirm.Background;
        }
        else if (_bulkSelectionMode == BulkSelectionMode.AssignZone2)
        {
            TxtBulkPrompt.Text = $"Selecciona los archivos para Zona 2 ({selectedCount} marcados)";
            BtnBulkConfirm.Content = "Confirmar";
            BtnBulkConfirm.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#8B5E3C"));
            BtnBulkConfirm.BorderBrush = BtnBulkConfirm.Background;
        }
        else if (_bulkSelectionMode == BulkSelectionMode.Delete)
        {
            TxtBulkPrompt.Text = "Modo eliminación múltiple: marca los elementos a retirar";
            BtnBulkConfirm.Content = $"Confirmar Eliminación ({selectedCount})";
            BtnBulkConfirm.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#991B1B"));
            BtnBulkConfirm.BorderBrush = BtnBulkConfirm.Background;
        }
    }

    private void BulkItemCheckBox_Click(object sender, RoutedEventArgs e)
    {
        UpdateBulkSelectionBanner();
    }

    private void BtnBulkToggleAll_Click(object sender, RoutedEventArgs e)
    {
        bool allSelected = MediaItems.Count > 0 && MediaItems.All(x => x.IsSelectedForBulkAction);
        bool targetState = !allSelected;

        foreach (var item in MediaItems)
        {
            item.IsSelectedForBulkAction = targetState;
        }

        UpdateBulkSelectionBanner();
    }

    private void BtnBulkConfirm_Click(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded || _dbService == null) return;

        if (_bulkSelectionMode is BulkSelectionMode.AssignZone1 or BulkSelectionMode.AssignZone2)
        {
            int targetZone = _bulkSelectionMode == BulkSelectionMode.AssignZone1 ? 1 : 2;
            int otherZone = targetZone == 1 ? 2 : 1;

            foreach (var item in MediaItems)
            {
                item.ScreenZone = item.IsSelectedForBulkAction ? targetZone : otherZone;
            }

            _dbService.SavePlaylist(MediaItems);
            ExitBulkSelectionMode();
            _displayWindow?.UpdatePlaylist(MediaItems, restartIfEmptyOrSingle: true);
            UpdateTelemetryPanel();
            FlashAutoSaveIndicator();
            return;
        }

        if (_bulkSelectionMode == BulkSelectionMode.Delete)
        {
            var toDelete = MediaItems.Where(x => x.IsSelectedForBulkAction).ToList();
            if (toDelete.Count == 0)
            {
                ExitBulkSelectionMode();
                return;
            }

            _dbService.DeleteMediaItems(toDelete.Select(x => x.Id));
            foreach (var item in toDelete)
            {
                MediaItems.Remove(item);
            }

            for (int i = 0; i < MediaItems.Count; i++)
            {
                MediaItems[i].DisplayOrder = i + 1;
            }

            ExitBulkSelectionMode();
            RefreshEmptyHint();
            RefreshInsertAnchorBanner();
            _displayWindow?.UpdatePlaylist(MediaItems, restartIfEmptyOrSingle: true);
            UpdateTelemetryPanel();
            FlashAutoSaveIndicator();
        }
    }

    private void BtnBulkCancel_Click(object sender, RoutedEventArgs e)
    {
        ExitBulkSelectionMode();
    }

    private void BtnPreviewZone1_Click(object sender, RoutedEventArgs e)
    {
        MoveExternalCaptureZoneFromPreview(1);
    }

    private void BtnPreviewZone2_Click(object sender, RoutedEventArgs e)
    {
        MoveExternalCaptureZoneFromPreview(2);
    }

    private void MoveExternalCaptureZoneFromPreview(int targetZone)
    {
        if (_displayWindow == null || !_displayWindow.IsLiveCapturing || !IsSplitLayout)
        {
            return;
        }

        int normalized = targetZone == 2 ? 2 : 1;
        _displayWindow.MoveExternalCaptureToZone(normalized);
        UpdatePreviewZoneButtons();
        RefreshTopBarStatus();
        UpdateTelemetryPanel();
    }

    private void UpdatePreviewZoneButtons()
    {
        if (BtnPreviewZone1 == null || BtnPreviewZone2 == null ||
            TxtPreviewZone1 == null || TxtPreviewZone2 == null)
        {
            return;
        }

        string z1Base = IsSplitHorizontal ? "Zona 1: Superior" : "Zona 1: Izquierda";
        string z2Base = IsSplitHorizontal ? "Zona 2: Inferior" : "Zona 2: Derecha";

        bool canSwitchCapture = _displayWindow?.IsLiveCapturing == true && IsSplitLayout;
        if (!canSwitchCapture)
        {
            TxtPreviewZone1.Text = z1Base;
            TxtPreviewZone2.Text = z2Base;
            TxtPreviewZone1.FontWeight = FontWeights.SemiBold;
            TxtPreviewZone2.FontWeight = FontWeights.SemiBold;

            BtnPreviewZone1.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0B2545"));
            BtnPreviewZone2.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#0B2545"));
            BtnPreviewZone1.BorderBrush = Brushes.Transparent;
            BtnPreviewZone2.BorderBrush = Brushes.Transparent;
            BtnPreviewZone1.IsHitTestVisible = false;
            BtnPreviewZone2.IsHitTestVisible = false;
            BtnPreviewZone1.Cursor = Cursors.Arrow;
            BtnPreviewZone2.Cursor = Cursors.Arrow;
            BtnPreviewZone1.ToolTip = null;
            BtnPreviewZone2.ToolTip = null;
            return;
        }

        int liveZone = _displayWindow!.LiveCaptureTargetZone == 2 ? 2 : 1;
        var activeBg = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#014C97"));
        var activeBorder = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#CEA284"));
        var idleBg = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#1E293B"));
        var idleBorder = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#64748B"));

        BtnPreviewZone1.IsHitTestVisible = true;
        BtnPreviewZone2.IsHitTestVisible = true;
        BtnPreviewZone1.Cursor = Cursors.Hand;
        BtnPreviewZone2.Cursor = Cursors.Hand;

        if (liveZone == 1 || (_displayWindow!.IsZone1Capturing && !_displayWindow.IsZone2Capturing))
        {
            TxtPreviewZone1.Text = $"{z1Base} (En Vivo)";
            TxtPreviewZone1.FontWeight = FontWeights.Bold;
            BtnPreviewZone1.Background = activeBg;
            BtnPreviewZone1.BorderBrush = activeBorder;
            BtnPreviewZone1.ToolTip = _displayWindow.IsZone2Capturing
                ? "Clic para intercambiar Zona 1 y Zona 2"
                : "La transmisión externa en vivo está activa en Zona 1";

            TxtPreviewZone2.Text = _displayWindow.IsZone2Capturing ? $"{z2Base} (En Vivo)" : z2Base;
            TxtPreviewZone2.FontWeight = _displayWindow.IsZone2Capturing ? FontWeights.Bold : FontWeights.SemiBold;
            BtnPreviewZone2.Background = _displayWindow.IsZone2Capturing ? activeBg : idleBg;
            BtnPreviewZone2.BorderBrush = _displayWindow.IsZone2Capturing ? activeBorder : idleBorder;
            BtnPreviewZone2.ToolTip = _displayWindow.IsZone2Capturing
                ? "Clic para intercambiar Zona 1 y Zona 2"
                : "Clic para mover la transmisión en vivo a esta zona";
        }
        else
        {
            TxtPreviewZone1.Text = z1Base;
            TxtPreviewZone1.FontWeight = FontWeights.SemiBold;
            BtnPreviewZone1.Background = idleBg;
            BtnPreviewZone1.BorderBrush = idleBorder;
            BtnPreviewZone1.ToolTip = "Clic para mover la transmisión en vivo a esta zona";

            TxtPreviewZone2.Text = $"{z2Base} (En Vivo)";
            TxtPreviewZone2.FontWeight = FontWeights.Bold;
            BtnPreviewZone2.Background = activeBg;
            BtnPreviewZone2.BorderBrush = activeBorder;
            BtnPreviewZone2.ToolTip = "La transmisión externa en vivo está activa en Zona 2";
        }
    }

    private void BtnMoveUp_Click(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded || _dbService == null) return;
        if (sender is Button btn && btn.Tag is MediaItem item)
        {
            int index = MediaItems.IndexOf(item);
            if (index > 0)
            {
                MediaItems.Move(index, index - 1);
                PersistNewOrder();
            }
        }
    }

    private void BtnMoveDown_Click(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded || _dbService == null) return;
        if (sender is Button btn && btn.Tag is MediaItem item)
        {
            int index = MediaItems.IndexOf(item);
            if (index >= 0 && index < MediaItems.Count - 1)
            {
                MediaItems.Move(index, index + 1);
                PersistNewOrder();
            }
        }
    }

    private void BtnDelete_Click(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded || _dbService == null) return;
        if (sender is Button btn && btn.Tag is MediaItem item)
        {
            _dbService.DeleteMediaItem(item.Id);
            MediaItems.Remove(item);
            for (int i = 0; i < MediaItems.Count; i++)
            {
                MediaItems[i].DisplayOrder = i + 1;
            }
            RefreshEmptyHint();
            RefreshInsertAnchorBanner();
            _displayWindow?.UpdatePlaylist(MediaItems, restartIfEmptyOrSingle: MediaItems.Count <= 1);
            UpdateTelemetryPanel();
            FlashAutoSaveIndicator();
        }
    }

    private void PersistNewOrder()
    {
        _dbService.SaveAllOrder(MediaItems);
        RefreshInsertAnchorBanner();
        _displayWindow?.UpdatePlaylist(MediaItems);
        UpdateTelemetryPanel();
        FlashAutoSaveIndicator();
    }

    // ========================================================================
    // DRAG & DROP + AUTO-SCROLL SUAVE: Reordenamiento + Arrastrar archivos + Selección de Inserción
    // ========================================================================
    private void PlaylistListBox_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        SmoothScrollHelper.HandlePreviewMouseWheel(sender, e);
    }

    private void PlaylistListBox_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _canStartDrag = false;
        _didDragOccur = false;
        _pendingDragItem = null;

        if (e.OriginalSource is not DependencyObject sourceObj)
        {
            return;
        }

        if (FindAncestor<TextBox>(sourceObj) != null ||
            FindAncestor<ComboBox>(sourceObj) != null ||
            FindAncestor<CheckBox>(sourceObj) != null ||
            FindAncestor<Button>(sourceObj) != null ||
            FindAncestor<Slider>(sourceObj) != null ||
            FindAncestor<ScrollBar>(sourceObj) != null)
        {
            return;
        }

        var rowItem = ResolveMediaItemFromElement(sourceObj);
        if (rowItem != null)
        {
            if (IsBulkSelectionActive)
            {
                rowItem.IsSelectedForBulkAction = !rowItem.IsSelectedForBulkAction;
                UpdateBulkSelectionBanner();
                e.Handled = true;
                return;
            }

            _dragStartPoint = e.GetPosition(null);
            _pendingDragItem = rowItem;
            _canStartDrag = true;
        }
    }

    private void PlaylistListBox_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!_didDragOccur && !IsBulkSelectionActive && _pendingDragItem != null && _canStartDrag)
        {
            SelectInsertAnchor(_pendingDragItem);
        }

        _canStartDrag = false;
        _didDragOccur = false;
        _pendingDragItem = null;
    }

    private void PlaylistListBox_PreviewMouseMove(object sender, MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed || !_canStartDrag || _pendingDragItem == null)
        {
            return;
        }

        Point position = e.GetPosition(null);
        if (Math.Abs(position.X - _dragStartPoint.X) > SystemParameters.MinimumHorizontalDragDistance ||
            Math.Abs(position.Y - _dragStartPoint.Y) > SystemParameters.MinimumVerticalDragDistance)
        {
            var draggedItem = _pendingDragItem;
            _canStartDrag = false;
            _didDragOccur = true;
            _pendingDragItem = null;
            _activeDraggedItem = draggedItem;

            DependencyObject dragSource = (PlaylistListBox.ItemContainerGenerator.ContainerFromItem(draggedItem) as DependencyObject)
                ?? PlaylistListBox;

            try
            {
                draggedItem.IsBeingDragged = true;
                ShowDragGhost(draggedItem, e.GetPosition(DragGhostCanvas));
                DragDrop.DoDragDrop(dragSource, draggedItem, DragDropEffects.Move);
            }
            finally
            {
                ClearDragVisualState();
            }
        }
    }

    private static MediaItem? ResolveMediaItemFromElement(DependencyObject? current)
    {
        while (current != null)
        {
            if (current is Border border && border.DataContext is MediaItem borderItem)
            {
                return borderItem;
            }
            if (current is Grid grid && grid.DataContext is MediaItem gridItem)
            {
                return gridItem;
            }
            if (current is ListBoxItem lbi && lbi.DataContext is MediaItem listItem)
            {
                return listItem;
            }

            current = GetSafeParent(current);
        }

        return null;
    }

    private void ShowDragGhost(MediaItem item, Point canvasPos)
    {
        DragGhostTitle.Text = $"{item.OrderLabel} — {item.FileName}";
        if (item.IsVideo)
        {
            DragGhostImage.Visibility = Visibility.Collapsed;
            DragGhostVideoBadge.Visibility = Visibility.Visible;
        }
        else
        {
            DragGhostImage.Source = item.ThumbnailSource;
            DragGhostImage.Visibility = Visibility.Visible;
            DragGhostVideoBadge.Visibility = Visibility.Collapsed;
        }

        Canvas.SetLeft(DragGhostBorder, canvasPos.X + 14);
        Canvas.SetTop(DragGhostBorder, canvasPos.Y - 22);
        DragGhostCanvas.Visibility = Visibility.Visible;
    }

    private void StopDragAutoScroll()
    {
        _dragAutoScrollDelta = 0.0;
        _dragAutoScrollTimer.Stop();
    }

    private void DragAutoScrollTimer_Tick(object? sender, EventArgs e)
    {
        if (_playlistScrollViewer == null || Math.Abs(_dragAutoScrollDelta) < 0.01)
        {
            StopDragAutoScroll();
            return;
        }

        double currentOffset = _playlistScrollViewer.VerticalOffset;
        double nextOffset = Math.Clamp(currentOffset + _dragAutoScrollDelta, 0.0, _playlistScrollViewer.ScrollableHeight);
        if (Math.Abs(nextOffset - currentOffset) < 0.01)
        {
            StopDragAutoScroll();
            return;
        }

        _playlistScrollViewer.ScrollToVerticalOffset(nextOffset);
        UpdateDropTargetAtPoint(_lastDragPosInList);
    }

    private void UpdateDropTargetAtPoint(Point pointInList)
    {
        var hit = VisualTreeHelper.HitTest(PlaylistListBox, pointInList);
        MediaItem? targetItem = hit?.VisualHit != null
            ? ResolveMediaItemFromElement(hit.VisualHit)
            : null;

        foreach (var entry in MediaItems)
        {
            entry.IsDropTarget = targetItem != null &&
                                 ReferenceEquals(entry, targetItem) &&
                                 !ReferenceEquals(entry, _activeDraggedItem);
        }
    }

    private void ClearDragVisualState()
    {
        StopDragAutoScroll();
        _activeDraggedItem = null;
        DragGhostCanvas.Visibility = Visibility.Collapsed;
        foreach (var entry in MediaItems)
        {
            entry.IsBeingDragged = false;
            entry.IsDropTarget = false;
        }
    }

    private void PlaylistListBox_QueryContinueDrag(object sender, QueryContinueDragEventArgs e)
    {
        if (e.EscapePressed || (e.KeyStates & DragDropKeyStates.LeftMouseButton) == 0)
        {
            StopDragAutoScroll();
        }
    }

    private void PlaylistListBox_DragOver(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(typeof(MediaItem)))
        {
            e.Effects = DragDropEffects.Move;
            var draggedItem = e.Data.GetData(typeof(MediaItem)) as MediaItem;
            _activeDraggedItem = draggedItem;

            Point canvasPos = e.GetPosition(DragGhostCanvas);
            Canvas.SetLeft(DragGhostBorder, canvasPos.X + 14);
            Canvas.SetTop(DragGhostBorder, canvasPos.Y - 22);
            if (DragGhostCanvas.Visibility != Visibility.Visible && draggedItem != null)
            {
                ShowDragGhost(draggedItem, canvasPos);
            }

            _lastDragPosInList = e.GetPosition(PlaylistListBox);
            _playlistScrollViewer ??= SmoothScrollHelper.FindDescendant<ScrollViewer>(PlaylistListBox);

            const double edgeZonePx = 65.0;
            double listHeight = PlaylistListBox.ActualHeight;
            double nextDelta = 0.0;

            if (_playlistScrollViewer != null && _playlistScrollViewer.ScrollableHeight > 0 && listHeight > 0)
            {
                if (_lastDragPosInList.Y < edgeZonePx && _playlistScrollViewer.VerticalOffset > 0)
                {
                    double ratio = Math.Clamp((edgeZonePx - _lastDragPosInList.Y) / edgeZonePx, 0.0, 1.0);
                    nextDelta = -(4.0 + ratio * 7.0);
                }
                else if (_lastDragPosInList.Y > listHeight - edgeZonePx &&
                         _playlistScrollViewer.VerticalOffset < _playlistScrollViewer.ScrollableHeight)
                {
                    double ratio = Math.Clamp((_lastDragPosInList.Y - (listHeight - edgeZonePx)) / edgeZonePx, 0.0, 1.0);
                    nextDelta = 4.0 + ratio * 7.0;
                }
            }

            _dragAutoScrollDelta = nextDelta;
            if (Math.Abs(_dragAutoScrollDelta) > 0.01)
            {
                if (!_dragAutoScrollTimer.IsEnabled)
                {
                    _dragAutoScrollTimer.Start();
                }
            }
            else
            {
                _dragAutoScrollTimer.Stop();
            }

            var targetItem = (e.OriginalSource as DependencyObject) != null
                ? ResolveMediaItemFromElement((DependencyObject)e.OriginalSource)
                : null;

            foreach (var entry in MediaItems)
            {
                entry.IsDropTarget = targetItem != null &&
                                     ReferenceEquals(entry, targetItem) &&
                                     !ReferenceEquals(entry, draggedItem);
            }

            e.Handled = true;
        }
        else if (e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            e.Effects = DragDropEffects.Copy;
            e.Handled = true;
        }
    }

    private void PlaylistListBox_DragLeave(object sender, DragEventArgs e)
    {
        Point pos = e.GetPosition(PlaylistListBox);
        if (pos.X < 0 || pos.Y < 0 || pos.X > PlaylistListBox.ActualWidth || pos.Y > PlaylistListBox.ActualHeight)
        {
            StopDragAutoScroll();
        }

        foreach (var entry in MediaItems)
        {
            entry.IsDropTarget = false;
        }
    }

    private void PlaylistListBox_Drop(object sender, DragEventArgs e)
    {
        StopDragAutoScroll();
        try
        {
            if (e.Data.GetDataPresent(typeof(MediaItem)))
            {
                var droppedData = e.Data.GetData(typeof(MediaItem)) as MediaItem;
                var targetItem = (e.OriginalSource as DependencyObject) != null
                    ? ResolveMediaItemFromElement((DependencyObject)e.OriginalSource)
                    : null;

                if (droppedData != null && targetItem != null && !ReferenceEquals(droppedData, targetItem))
                {
                    int removedIdx = MediaItems.IndexOf(droppedData);
                    int targetIdx = MediaItems.IndexOf(targetItem);

                    if (removedIdx >= 0 && targetIdx >= 0 && removedIdx != targetIdx)
                    {
                        MediaItems.Move(removedIdx, targetIdx);
                        PersistNewOrder();
                    }
                }
                e.Handled = true;
            }
            else if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                if (e.Data.GetData(DataFormats.FileDrop) is string[] files)
                {
                    AddFilesToPlaylist(files);
                }
                e.Handled = true;
            }
        }
        finally
        {
            ClearDragVisualState();
        }
    }

    private void Window_DragOver(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(typeof(MediaItem)))
        {
            Point canvasPos = e.GetPosition(DragGhostCanvas);
            Canvas.SetLeft(DragGhostBorder, canvasPos.X + 14);
            Canvas.SetTop(DragGhostBorder, canvasPos.Y - 22);
        }
        else if (e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            e.Effects = DragDropEffects.Copy;
            e.Handled = true;
        }
    }

    private void Window_Drop(object sender, DragEventArgs e)
    {
        if (e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            if (e.Data.GetData(DataFormats.FileDrop) is string[] files)
            {
                AddFilesToPlaylist(files);
            }
            e.Handled = true;
        }
    }

    private static DependencyObject? GetSafeParent(DependencyObject current)
    {
        if (current is Visual)
        {
            return VisualTreeHelper.GetParent(current);
        }
        return LogicalTreeHelper.GetParent(current);
    }

    private static T? FindAncestor<T>(DependencyObject? current) where T : DependencyObject
    {
        while (current != null)
        {
            if (current is T match)
            {
                return match;
            }
            current = GetSafeParent(current);
        }
        return null;
    }

    private void FlashAutoSaveIndicator()
    {
        if (!IsLoaded)
        {
            return;
        }

        var fadeIn = new DoubleAnimation(1.0, TimeSpan.FromMilliseconds(180));
        SavedToastBadge.BeginAnimation(OpacityProperty, fadeIn);
        _saveToastTimer.Stop();
        _saveToastTimer.Start();
    }

    private void PersistCurrentPlaybackPositionOnExit()
    {
        try
        {
            if (_displayWindow != null)
            {
                int currentIdx = Math.Max(0, _displayWindow.CurrentPlayingIndex);
                _screenConfig.LastPlayedIndex = currentIdx;
            }

            _dbService.SaveLastPlayedIndex(_screenConfig.LastPlayedIndex);
            _dbService.SaveScreenConfig(_screenConfig);
        }
        catch
        {
            // Evitar bloquear cierre por error de persistencia
        }
    }

    public void CloseForSystemExit()
    {
        WindowCaptureService.RestoreAllHiddenWindows();
        PersistCurrentPlaybackPositionOnExit();
        _allowClose = true;
        Close();
    }

    private void Window_Closing(object? sender, CancelEventArgs e)
    {
        bool isExplicitExit = _allowClose || (Application.Current is App app && app.IsExplicitExitRequested);
        if (!isExplicitExit)
        {
            e.Cancel = true;
            Hide();
            return;
        }

        WindowCaptureService.RestoreAllHiddenWindows();
        PersistCurrentPlaybackPositionOnExit();

        try
        {
            _dragAutoScrollTimer.Stop();
            _saveToastTimer.Stop();
            _telemetryTimer.Stop();
            _displayWindow?.Close();
        }
        catch
        {
            // Ignorar errores al cerrar ventana secundaria
        }
    }

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
