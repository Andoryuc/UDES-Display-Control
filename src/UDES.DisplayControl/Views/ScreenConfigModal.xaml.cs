using System.Windows;
using System.Windows.Input;
using UDES.DisplayControl.Models;
using UDES.DisplayControl.Services;

namespace UDES.DisplayControl.Views;

public partial class ScreenConfigModal : Window
{
    public sealed class MonitorOutputOption
    {
        public int Index { get; init; }
        public string DisplayLabel { get; init; } = string.Empty;
        public int BoundsLeft { get; init; }
        public int BoundsTop { get; init; }
        public int BoundsWidth { get; init; }
        public int BoundsHeight { get; init; }
        public bool IsPrimary { get; init; }
    }

    private readonly Action<int>? _onApplyGlobalDuration;
    private readonly Action<string>? _onApplyGlobalStretch;
    private readonly Action<int>? _onCaptureFpsChanged;
    private bool _isInitializingMonitors;
    private bool _isInitializingFps;

    public ScreenConfig Config { get; }
    public int SelectedCaptureFps { get; private set; } = 60;

    public List<KeyValuePair<string, string>> StretchOptions { get; } = new()
    {
        new("Uniform", "Proporcional"),
        new("Fill", "Rellenar Pantalla"),
        new("UniformToFill", "Recorte Centrado")
    };

    public List<KeyValuePair<int, string>> CaptureFpsOptions { get; } = new()
    {
        new(60, "60 FPS — Máxima Fluidez (Videos y Eventos en Vivo)"),
        new(30, "30 FPS — Estándar"),
        new(25, "25 FPS — Modo Ahorro de Recursos")
    };

    public ScreenConfigModal(
        ScreenConfig currentConfig,
        Action<int>? onApplyGlobalDuration = null,
        Action<string>? onApplyGlobalStretch = null,
        int currentCaptureFps = 60,
        Action<int>? onCaptureFpsChanged = null)
    {
        InitializeComponent();
        ModalLayoutHelper.ClampToWorkArea(this);

        _onApplyGlobalDuration = onApplyGlobalDuration;
        _onApplyGlobalStretch = onApplyGlobalStretch;
        _onCaptureFpsChanged = onCaptureFpsChanged;

        Config = new ScreenConfig
        {
            Id = currentConfig.Id,
            StartX = currentConfig.StartX,
            StartY = currentConfig.StartY,
            Width = currentConfig.Width,
            Height = currentConfig.Height,
            IsPaused = currentConfig.IsPaused,
            PauseImagePath = currentConfig.PauseImagePath,
            PauseStretchMode = currentConfig.PauseStretchMode,
            CustomTransitionLogoPath = currentConfig.CustomTransitionLogoPath,
            TransitionSpeedMs = currentConfig.TransitionSpeedMs,
            MuteVideos = currentConfig.MuteVideos,
            DefaultStretchMode = string.IsNullOrWhiteSpace(currentConfig.DefaultStretchMode) ? "Fill" : currentConfig.DefaultStretchMode,
            AutoCopyMedia = currentConfig.AutoCopyMedia,
            DefaultDurationSeconds = currentConfig.DefaultDurationSeconds < 1 ? 200 : currentConfig.DefaultDurationSeconds,
            StartDisplayHidden = currentConfig.StartDisplayHidden,
            LastPlayedIndex = currentConfig.LastPlayedIndex,
            LayoutMode = currentConfig.LayoutMode,
            LastCapturedProcess = currentConfig.LastCapturedProcess,
            LastCapturedTitle = currentConfig.LastCapturedTitle,
            MediaRetentionDays = currentConfig.MediaRetentionDays,
            AutoCompactOnPlay = currentConfig.AutoCompactOnPlay,
            SoftwareRenderMode = currentConfig.SoftwareRenderMode,
            LockScreenArea = currentConfig.LockScreenArea
        };

        TxtStartX.Text = Config.StartX.ToString();
        TxtStartY.Text = Config.StartY.ToString();
        TxtWidth.Text = Config.Width.ToString();
        TxtHeight.Text = Config.Height.ToString();

        TxtDefaultDuration.Text = Config.DefaultDurationSeconds.ToString();
        CmbDefaultStretch.ItemsSource = StretchOptions;
        CmbDefaultStretch.SelectedValue = Config.DefaultStretchMode;

        _isInitializingFps = true;
        SelectedCaptureFps = currentCaptureFps is 25 or 30 or 60 ? currentCaptureFps : 60;
        CmbCaptureFps.ItemsSource = CaptureFpsOptions;
        CmbCaptureFps.SelectedValue = SelectedCaptureFps;
        _isInitializingFps = false;

        ChkAutoShowDisplay.IsChecked = !Config.StartDisplayHidden;
        ChkAutoStartWindows.IsChecked = StartupRegistryService.IsAutoStartEnabled();
        ChkAllowMouseDragLed.IsChecked = !Config.LockScreenArea;

        LoadConnectedMonitors();
        ChkUnlockScreenArea.IsChecked = false;
        UpdateCalibrationLockState(isUnlocked: false);
    }

    private void LoadConnectedMonitors()
    {
        _isInitializingMonitors = true;
        try
        {
            var options = new List<MonitorOutputOption>();
            var screens = System.Windows.Forms.Screen.AllScreens;

            for (int i = 0; i < screens.Length; i++)
            {
                var scr = screens[i];
                var b = scr.Bounds;
                string role = scr.Primary ? "Principal" : "Salida Externa / LED";
                string label = $"Pantalla {i + 1} ({role}) — {b.Width} × {b.Height} (X={b.Left}, Y={b.Top})";

                options.Add(new MonitorOutputOption
                {
                    Index = i,
                    DisplayLabel = label,
                    BoundsLeft = b.Left,
                    BoundsTop = b.Top,
                    BoundsWidth = b.Width,
                    BoundsHeight = b.Height,
                    IsPrimary = scr.Primary
                });
            }

            CmbOutputMonitor.ItemsSource = options;

            if (options.Count > 0)
            {
                var exactOriginMatch = options.FirstOrDefault(m =>
                    m.BoundsLeft == Config.StartX && m.BoundsTop == Config.StartY);

                var containmentMatch = exactOriginMatch ?? options.FirstOrDefault(m =>
                    Config.StartX >= m.BoundsLeft && Config.StartX < m.BoundsLeft + m.BoundsWidth &&
                    Config.StartY >= m.BoundsTop && Config.StartY < m.BoundsTop + m.BoundsHeight);

                CmbOutputMonitor.SelectedItem = containmentMatch ?? options[0];
            }
        }
        catch
        {
            CmbOutputMonitor.ItemsSource = Array.Empty<MonitorOutputOption>();
        }
        finally
        {
            _isInitializingMonitors = false;
        }
    }

    private void ChkUnlockScreenArea_Changed(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded)
        {
            return;
        }

        UpdateCalibrationLockState(ChkUnlockScreenArea.IsChecked == true);
    }

    private void UpdateCalibrationLockState(bool isUnlocked)
    {
        CmbOutputMonitor.IsEnabled = isUnlocked;
        TxtStartX.IsEnabled = isUnlocked;
        TxtStartY.IsEnabled = isUnlocked;
        TxtWidth.IsEnabled = isUnlocked;
        TxtHeight.IsEnabled = isUnlocked;
        BtnRestoreUdesCalibration.IsEnabled = isUnlocked;

        ChkAllowMouseDragLed.Visibility = isUnlocked ? Visibility.Visible : Visibility.Collapsed;
        TxtCalibrationLockStatus.Text = isUnlocked
            ? "Edición desbloqueada: puede probar otra pantalla o restaurar la calibración oficial UDES."
            : "Calibración protegida (inmutable para evitar desajustes en la pantalla LED)";
    }

    private void CmbOutputMonitor_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (_isInitializingMonitors || ChkUnlockScreenArea.IsChecked != true)
        {
            return;
        }

        if (CmbOutputMonitor.SelectedItem is MonitorOutputOption selected)
        {
            TxtStartX.Text = selected.BoundsLeft.ToString();
            TxtStartY.Text = selected.IsPrimary
                ? ScreenConfig.OfficialUdesStartY.ToString()
                : selected.BoundsTop.ToString();
            TxtModalFeedback.Text = $"Coordenadas cargadas: Inicio X={TxtStartX.Text}, Inicio Y={TxtStartY.Text}. Pulse 'Aplicar' para guardar.";
            TxtModalFeedback.Visibility = Visibility.Visible;
        }
    }

    private void CmbCaptureFps_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (_isInitializingFps)
        {
            return;
        }

        if (CmbCaptureFps.SelectedValue is int fps)
        {
            SelectedCaptureFps = fps is 25 or 30 or 60 ? fps : 60;
            _onCaptureFpsChanged?.Invoke(SelectedCaptureFps);
            TxtModalFeedback.Text = $"Fluidez de captura ajustada en vivo a {SelectedCaptureFps} FPS.";
            TxtModalFeedback.Visibility = Visibility.Visible;
        }
    }

    private void BtnApplyDurationAll_Click(object sender, RoutedEventArgs e)
    {
        if (!int.TryParse(TxtDefaultDuration.Text, out int seconds) || seconds < 1)
        {
            MessageBox.Show(
                "Ingrese una cantidad de segundos válida (mínimo 1 segundo).",
                "Valor Inválido",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        Config.DefaultDurationSeconds = seconds;
        _onApplyGlobalDuration?.Invoke(seconds);
        TxtModalFeedback.Text = $"Tiempo global ({seconds} s) aplicado a toda la lista.";
        TxtModalFeedback.Visibility = Visibility.Visible;
    }

    private void BtnApplyStretchAll_Click(object sender, RoutedEventArgs e)
    {
        string stretch = CmbDefaultStretch.SelectedValue as string ?? "Fill";
        Config.DefaultStretchMode = stretch;
        _onApplyGlobalStretch?.Invoke(stretch);
        string label = StretchOptions.FirstOrDefault(x => x.Key == stretch).Value ?? stretch;
        TxtModalFeedback.Text = $"Encuadre '{label}' aplicado a toda la lista.";
        TxtModalFeedback.Visibility = Visibility.Visible;
    }

    private void ModalScrollViewer_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        SmoothScrollHelper.HandlePreviewMouseWheel(sender, e);
    }

    private void BtnRestoreUdesCalibration_Click(object sender, RoutedEventArgs e)
    {
        if (ChkUnlockScreenArea.IsChecked != true)
        {
            return;
        }

        _isInitializingMonitors = true;
        try
        {
            if (CmbOutputMonitor.ItemsSource is IEnumerable<MonitorOutputOption> options)
            {
                var primary = options.FirstOrDefault(m => m.IsPrimary) ?? options.FirstOrDefault();
                if (primary != null)
                {
                    CmbOutputMonitor.SelectedItem = primary;
                }
            }

            TxtStartX.Text = ScreenConfig.OfficialUdesStartX.ToString();
            TxtStartY.Text = ScreenConfig.OfficialUdesStartY.ToString();
            TxtWidth.Text = ScreenConfig.OfficialUdesWidth.ToString();
            TxtHeight.Text = ScreenConfig.OfficialUdesHeight.ToString();
            ChkAllowMouseDragLed.IsChecked = false;
        }
        finally
        {
            _isInitializingMonitors = false;
        }

        TxtModalFeedback.Text = "Calibración oficial UDES restaurada (Pantalla 1, X:0, Y:250 — 321×241). Pulse 'Aplicar' para guardar.";
        TxtModalFeedback.Visibility = Visibility.Visible;
    }

    private void BtnCancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void BtnSave_Click(object sender, RoutedEventArgs e)
    {
        if (ChkUnlockScreenArea.IsChecked == true)
        {
            if (!int.TryParse(TxtStartX.Text, out int x) ||
                !int.TryParse(TxtStartY.Text, out int y) ||
                !int.TryParse(TxtWidth.Text, out int w) ||
                !int.TryParse(TxtHeight.Text, out int h) ||
                w < 100 || h < 100)
            {
                MessageBox.Show(
                    "Por favor ingrese valores numéricos válidos (Ancho y Alto mínimos de 100 px).",
                    "Valores Inválidos",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            Config.StartX = x;
            Config.StartY = y;
            Config.Width = w;
            Config.Height = h;
            Config.LockScreenArea = !(ChkAllowMouseDragLed.IsChecked == true);
        }

        if (int.TryParse(TxtDefaultDuration.Text, out int defSec) && defSec >= 1)
        {
            Config.DefaultDurationSeconds = defSec;
        }

        if (CmbDefaultStretch.SelectedValue is string selStretch && !string.IsNullOrWhiteSpace(selStretch))
        {
            Config.DefaultStretchMode = selStretch;
        }

        if (CmbCaptureFps.SelectedValue is int selFps)
        {
            SelectedCaptureFps = selFps is 25 or 30 or 60 ? selFps : 60;
            _onCaptureFpsChanged?.Invoke(SelectedCaptureFps);
        }

        Config.StartDisplayHidden = !(ChkAutoShowDisplay.IsChecked == true);

        StartupRegistryService.SetAutoStart(ChkAutoStartWindows.IsChecked == true);

        DialogResult = true;
        Close();
    }
}
