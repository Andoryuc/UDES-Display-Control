using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
using UDES.DisplayControl.Models;
using UDES.DisplayControl.Services;

namespace UDES.DisplayControl.Views;

public partial class SettingsModal : Window
{
    private readonly Func<int, MediaRetentionResult>? _onCleanExpiredNow;

    public int SelectedRetentionDays { get; private set; }
    public bool AutoCompactOnPlay { get; private set; }
    public int SelectedCaptureFps { get; private set; }
    public bool AutoStartWithWindows { get; private set; }
    public bool SoftwareRenderMode { get; private set; }

    public List<KeyValuePair<int, string>> RetentionOptions { get; } = new()
    {
        new(0, "Permanente (No eliminar automáticamente)"),
        new(30, "Cada 30 días"),
        new(15, "Cada 15 días"),
        new(7, "Cada 7 días (1 semana)")
    };

    public List<KeyValuePair<int, string>> CaptureFpsOptions { get; } = new()
    {
        new(60, "60 FPS — Máxima Fluidez"),
        new(30, "30 FPS — Estándar"),
        new(25, "25 FPS — Modo Ahorro de Recursos")
    };

    public SettingsModal(
        ScreenConfig currentConfig,
        int currentCaptureFps,
        Func<int, MediaRetentionResult>? onCleanExpiredNow = null)
    {
        InitializeComponent();
        ModalLayoutHelper.ClampToWorkArea(this);
        _onCleanExpiredNow = onCleanExpiredNow;

        SelectedRetentionDays = DatabaseService.NormalizeRetentionDays(currentConfig.MediaRetentionDays);
        AutoCompactOnPlay = currentConfig.AutoCompactOnPlay;
        SelectedCaptureFps = currentCaptureFps is 25 or 30 or 60 ? currentCaptureFps : 60;
        AutoStartWithWindows = StartupRegistryService.IsAutoStartEnabled();
        SoftwareRenderMode = currentConfig.SoftwareRenderMode;

        CmbMediaRetention.ItemsSource = RetentionOptions;
        CmbMediaRetention.SelectedValue = SelectedRetentionDays;

        ChkAutoCompactOnPlay.IsChecked = AutoCompactOnPlay;

        CmbCaptureFps.ItemsSource = CaptureFpsOptions;
        CmbCaptureFps.SelectedValue = SelectedCaptureFps;

        ChkAutoStartWindows.IsChecked = AutoStartWithWindows;
        ChkSoftwareRenderMode.IsChecked = SoftwareRenderMode;

        AppPaths.EnsureDirectories();
        TxtMediaPath.Text = AppPaths.MediaDirectory;
        RefreshMediaFolderStats();
    }

    private void RefreshMediaFolderStats()
    {
        (int count, long totalBytes) = MediaRetentionService.GetMediaFolderStats();
        double mb = totalBytes / (1024.0 * 1024.0);
        TxtMediaStats.Text = $"Archivos almacenados: {count} archivo(s) — {mb:0.00} MB";
    }

    private void BtnOpenMediaFolder_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            AppPaths.EnsureDirectories();
            Process.Start(new ProcessStartInfo
            {
                FileName = AppPaths.MediaDirectory,
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            ShowFeedback($"No se pudo abrir la carpeta Media: {ex.Message}", isWarning: true);
        }
    }

    private void BtnCleanExpiredNow_Click(object sender, RoutedEventArgs e)
    {
        int retentionDays = CmbMediaRetention.SelectedValue is int d ? d : 0;
        if (retentionDays <= 0)
        {
            ShowFeedback(
                "La retención está configurada como Permanente. Seleccione 30, 15 o 7 días si desea limpiar archivos antiguos.",
                isWarning: false);
            return;
        }

        if (_onCleanExpiredNow == null)
        {
            return;
        }

        MediaRetentionResult result = _onCleanExpiredNow(retentionDays);
        RefreshMediaFolderStats();

        if (result.RemovedPlaylistItems == 0 && result.DeletedFilesCount == 0)
        {
            ShowFeedback($"No se encontraron archivos con más de {retentionDays} días de antigüedad.", isWarning: false);
        }
        else
        {
            double freedMb = result.FreedBytes / (1024.0 * 1024.0);
            ShowFeedback(
                $"Limpieza completada: {result.DeletedFilesCount} archivo(s) eliminado(s), {result.RemovedPlaylistItems} ítem(s) depurado(s), {freedMb:0.00} MB liberados.",
                isWarning: false);
        }
    }

    private void ShowFeedback(string message, bool isWarning)
    {
        TxtSettingsFeedback.Text = message;
        TxtSettingsFeedback.Foreground = new System.Windows.Media.SolidColorBrush(
            isWarning
                ? System.Windows.Media.Color.FromRgb(153, 27, 27)
                : System.Windows.Media.Color.FromRgb(1, 76, 151));
        TxtSettingsFeedback.Visibility = Visibility.Visible;
    }

    private void ModalScrollViewer_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        SmoothScrollHelper.HandlePreviewMouseWheel(sender, e);
    }

    private void BtnCancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void BtnSave_Click(object sender, RoutedEventArgs e)
    {
        SelectedRetentionDays = DatabaseService.NormalizeRetentionDays(
            CmbMediaRetention.SelectedValue is int d ? d : 0);
        AutoCompactOnPlay = ChkAutoCompactOnPlay.IsChecked == true;
        SelectedCaptureFps = CmbCaptureFps.SelectedValue is int fps && (fps is 25 or 30 or 60) ? fps : 60;
        AutoStartWithWindows = ChkAutoStartWindows.IsChecked == true;
        SoftwareRenderMode = ChkSoftwareRenderMode.IsChecked == true;

        StartupRegistryService.SetAutoStart(AutoStartWithWindows);

        DialogResult = true;
        Close();
    }
}
