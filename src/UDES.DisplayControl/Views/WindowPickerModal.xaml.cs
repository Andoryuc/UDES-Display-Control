using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using UDES.DisplayControl.Services;

namespace UDES.DisplayControl.Views;

public partial class WindowPickerModal : Window
{
    private readonly DispatcherTimer _previewTimer;

    public ExternalWindowInfo? SelectedWindow { get; private set; }
    public int SelectedTargetZone { get; private set; }

    public List<KeyValuePair<int, string>> CaptureTargetZoneOptions { get; } = new()
    {
        new(0, "Pantalla Completa 100%"),
        new(1, "Zona 1 — Mitad 50%"),
        new(2, "Zona 2 — Mitad 50%")
    };

    public WindowPickerModal(int initialTargetZone = 0)
    {
        InitializeComponent();
        ModalLayoutHelper.ClampToWorkArea(this);

        CmbCaptureTargetZone.ItemsSource = CaptureTargetZoneOptions;
        CmbCaptureTargetZone.SelectedValue = initialTargetZone is 1 or 2 ? initialTargetZone : 0;

        _previewTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(200)
        };
        _previewTimer.Tick += PreviewTimer_Tick;

        Closed += (_, _) => _previewTimer.Stop();

        LoadOpenWindows();
        _previewTimer.Start();
    }

    private void LoadOpenWindows()
    {
        var prevHandle = (WindowsDataGrid.SelectedItem as ExternalWindowInfo)?.Handle ?? IntPtr.Zero;
        var windows = WindowCaptureService.GetOpenWindows();
        WindowsDataGrid.ItemsSource = windows;
        TxtWindowCount.Text = $"Ventanas activas detectadas: {windows.Count}";

        if (windows.Count > 0)
        {
            var match = prevHandle != IntPtr.Zero
                ? windows.FirstOrDefault(w => w.Handle == prevHandle)
                : null;
            WindowsDataGrid.SelectedItem = match ?? windows[0];
        }
        else
        {
            UpdateSelectedPreview();
        }
    }

    private void WindowsDataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        UpdateSelectedPreview();
    }

    private void PreviewTimer_Tick(object? sender, EventArgs e)
    {
        UpdateSelectedPreview();
    }

    private void UpdateSelectedPreview()
    {
        if (WindowsDataGrid.SelectedItem is not ExternalWindowInfo info)
        {
            PreviewCaptureImage.Source = null;
            TxtNoPreviewHint.Visibility = Visibility.Visible;
            TxtSelectedProcess.Text = "—";
            TxtSelectedTitle.Text = "Sin selección";
            TxtSelectedDimensions.Text = "Resolución: —";
            return;
        }

        TxtSelectedProcess.Text = info.ProcessName;
        TxtSelectedTitle.Text = info.WindowTitle;
        TxtSelectedDimensions.Text = $"Resolución: {info.DimensionsText}";

        var frame = WindowCaptureService.CaptureWindow(info.Handle);
        if (frame != null)
        {
            PreviewCaptureImage.Source = frame;
            TxtNoPreviewHint.Visibility = Visibility.Collapsed;
        }
        else
        {
            PreviewCaptureImage.Source = null;
            TxtNoPreviewHint.Visibility = Visibility.Visible;
        }
    }

    private void WindowsDataGrid_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        SmoothScrollHelper.HandlePreviewMouseWheel(sender, e);
    }

    private void BtnRefresh_Click(object sender, RoutedEventArgs e)
    {
        LoadOpenWindows();
    }

    private void BtnCancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void BtnProject_Click(object sender, RoutedEventArgs e)
    {
        ConfirmSelection();
    }

    private void WindowsDataGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        ConfirmSelection();
    }

    private void ConfirmSelection()
    {
        if (WindowsDataGrid.SelectedItem is not ExternalWindowInfo info)
        {
            MessageBox.Show(
                "Seleccione una ventana activa de la lista para iniciar la proyección en vivo.",
                "Selección Requerida — UDES Display Control",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            return;
        }

        SelectedWindow = info;
        SelectedTargetZone = CmbCaptureTargetZone.SelectedValue is int zone && zone is 1 or 2 ? zone : 0;
        DialogResult = true;
        Close();
    }
}
