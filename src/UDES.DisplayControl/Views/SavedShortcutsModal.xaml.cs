using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;
using UDES.DisplayControl.Models;
using UDES.DisplayControl.Services;

namespace UDES.DisplayControl.Views;

public partial class SavedShortcutsModal : Window
{
    private readonly DatabaseService _dbService;
    private readonly Action? _onSavedCallback;
    private readonly List<InstalledAppOption> _registeredApps;

    public ObservableCollection<SavedShortcut> Shortcuts { get; } = new();
    public ExternalWindowInfo? SelectedWindowToProject { get; private set; }
    public int SelectedTargetZone { get; private set; }

    public List<KeyValuePair<int, string>> CaptureTargetZoneOptions { get; } = new()
    {
        new(0, "Pantalla Completa 100%"),
        new(1, "Zona 1 — Mitad 50%"),
        new(2, "Zona 2 — Mitad 50%")
    };

    public SavedShortcutsModal(DatabaseService dbService, Action? onSavedCallback = null, int initialTargetZone = 0)
    {
        _dbService = dbService;
        _onSavedCallback = onSavedCallback;
        _registeredApps = WindowCaptureService.DetectRegisteredAppPaths();

        InitializeComponent();
        ModalLayoutHelper.ClampToWorkArea(this);
        ShortcutsListBox.ItemsSource = Shortcuts;

        CmbCaptureTargetZone.ItemsSource = CaptureTargetZoneOptions;
        SelectedTargetZone = initialTargetZone is 1 or 2 ? initialTargetZone : 0;
        CmbCaptureTargetZone.SelectedValue = SelectedTargetZone;

        LoadShortcuts();
        PrefillFromActiveCapture();
    }

    private void PrefillFromActiveCapture()
    {
        var activeInfo = WindowCaptureService.GetActiveCaptureInfo();
        if (!activeInfo.IsExternalCaptureActive)
        {
            return;
        }

        string title = !string.IsNullOrWhiteSpace(activeInfo.CleanWindowTitle)
            ? activeInfo.CleanWindowTitle
            : activeInfo.ProcessName;

        string exePath = activeInfo.ExecutablePath;
        if (string.IsNullOrWhiteSpace(exePath) && !string.IsNullOrWhiteSpace(activeInfo.ProcessName))
        {
            var matched = _registeredApps.FirstOrDefault(a =>
                string.Equals(a.ProcessName, activeInfo.ProcessName, StringComparison.OrdinalIgnoreCase));
            exePath = matched?.ExecutablePath ?? (activeInfo.ProcessName + ".exe");
        }

        TxtDisplayName.Text = title;
        TxtExecutablePath.Text = exePath;
        TxtTargetUrl.Text = activeInfo.TargetUrl;

        TxtActionStatus.Text = !string.IsNullOrWhiteSpace(activeInfo.TargetUrl)
            ? $"Pre-llenado automático desde la transmisión activa ({activeInfo.ProcessName})."
            : $"Programa en transmisión detectado ({activeInfo.ProcessName}). Pegue el enlace web si desea guardarlo.";
    }

    private void LoadShortcuts()
    {
        Shortcuts.Clear();
        foreach (var item in _dbService.GetSavedShortcuts())
        {
            Shortcuts.Add(item);
        }

        TxtShortcutsCount.Text = $"Accesos guardados: {Shortcuts.Count}";
        EmptyShortcutsHint.Visibility = Shortcuts.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void BtnBrowseApp_Click(object sender, RoutedEventArgs e)
    {
        string programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        var dialog = new OpenFileDialog
        {
            Title = "Seleccionar Programa o Navegador (.exe)",
            Filter = "Aplicaciones (*.exe)|*.exe",
            InitialDirectory = Directory.Exists(programFiles) ? programFiles : string.Empty,
            CheckFileExists = true
        };

        if (dialog.ShowDialog(this) == true)
        {
            TxtExecutablePath.Text = dialog.FileName;
        }
    }

    private void BtnInstalledAppsMenu_Click(object sender, RoutedEventArgs e)
    {
        if (_registeredApps.Count == 0)
        {
            MessageBox.Show(
                "No se encontraron ejecutables registrados en App Paths de Windows. Utilice 'Examinar (.exe)...'.",
                "Sin Programas Detectados — UDES Display Control",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            return;
        }

        var menu = new ContextMenu();
        foreach (var app in _registeredApps)
        {
            var menuItem = new MenuItem
            {
                Header = $"{app.DisplayName} ({Path.GetFileName(app.ExecutablePath)})",
                Tag = app
            };
            menuItem.Click += (_, _) =>
            {
                TxtExecutablePath.Text = app.ExecutablePath;
            };
            menu.Items.Add(menuItem);
        }

        menu.PlacementTarget = BtnInstalledAppsMenu;
        menu.IsOpen = true;
    }

    private void BtnSaveShortcut_Click(object sender, RoutedEventArgs e)
    {
        string displayName = TxtDisplayName.Text.Trim();
        if (string.IsNullOrWhiteSpace(displayName))
        {
            MessageBox.Show(
                "Ingrese un nombre identificador para el acceso directo (por ejemplo: TeleUDES).",
                "Campo Requerido — UDES Display Control",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            TxtDisplayName.Focus();
            return;
        }

        string rawExeInput = TxtExecutablePath.Text.Trim().Trim('"');
        string targetUrl = TxtTargetUrl.Text.Trim();

        if (string.IsNullOrWhiteSpace(rawExeInput))
        {
            MessageBox.Show(
                "Ingrese o seleccione la ruta del programa o navegador (.exe) mediante 'Examinar (.exe)...'.",
                "Aplicación Requerida — UDES Display Control",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            TxtExecutablePath.Focus();
            return;
        }

        string resolvedExePath = ResolveExecutablePath(rawExeInput);
        if (string.IsNullOrWhiteSpace(resolvedExePath))
        {
            MessageBox.Show(
                "La ruta del ejecutable (.exe) no es válida o el archivo no existe. Use 'Examinar (.exe)...' para seleccionarlo.",
                "Ejecutable No Encontrado — UDES Display Control",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            TxtExecutablePath.Focus();
            return;
        }

        string appName = Path.GetFileNameWithoutExtension(resolvedExePath);
        var shortcut = new SavedShortcut
        {
            DisplayName = displayName,
            BrowserOrApp = appName,
            ExecutablePath = resolvedExePath,
            TargetUrl = targetUrl
        };

        _dbService.AddSavedShortcut(shortcut);
        LoadShortcuts();
        _onSavedCallback?.Invoke();

        TxtDisplayName.Text = string.Empty;
        TxtExecutablePath.Text = string.Empty;
        TxtTargetUrl.Text = string.Empty;
        TxtActionStatus.Text = $"Acceso '{shortcut.DisplayName}' guardado correctamente.";
    }

    private string ResolveExecutablePath(string rawInput)
    {
        if (File.Exists(rawInput))
        {
            return rawInput;
        }

        string normalizedName = Path.GetFileNameWithoutExtension(rawInput);
        var registeredMatch = _registeredApps.FirstOrDefault(a =>
            string.Equals(a.ProcessName, normalizedName, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(Path.GetFileName(a.ExecutablePath), rawInput, StringComparison.OrdinalIgnoreCase));

        return registeredMatch?.ExecutablePath ?? string.Empty;
    }

    private void BtnDeleteShortcut_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is SavedShortcut shortcut)
        {
            _dbService.DeleteSavedShortcut(shortcut.Id);
            LoadShortcuts();
            _onSavedCallback?.Invoke();
            TxtActionStatus.Text = $"Acceso '{shortcut.DisplayName}' eliminado.";
        }
    }

    private async void BtnProjectShortcut_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn || btn.Tag is not SavedShortcut shortcut)
        {
            return;
        }

        IsEnabled = false;
        try
        {
            var existingWindow = WindowCaptureService.FindWindowForShortcut(shortcut);
            if (existingWindow != null)
            {
                WindowCaptureService.RestoreIfMinimized(existingWindow.Handle);
                WindowCaptureService.FocusWindow(existingWindow.Handle);
                SelectedWindowToProject = existingWindow;
                SelectedTargetZone = CmbCaptureTargetZone.SelectedValue is int existingZone && existingZone is 1 or 2 ? existingZone : 0;
                DialogResult = true;
                Close();
                return;
            }

            string fileNameToLaunch = !string.IsNullOrWhiteSpace(shortcut.ExecutablePath)
                ? shortcut.ExecutablePath
                : shortcut.TargetUrl;

            if (string.IsNullOrWhiteSpace(fileNameToLaunch))
            {
                MessageBox.Show(
                    "El acceso seleccionado no tiene una ruta de ejecutable o URL válida.",
                    "Error de Ejecución — UDES Display Control",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            TxtActionStatus.Text = $"Iniciando '{shortcut.DisplayName}' para transmisión en vivo...";

            var startInfo = new ProcessStartInfo
            {
                FileName = fileNameToLaunch,
                Arguments = string.IsNullOrWhiteSpace(shortcut.ExecutablePath) ? string.Empty : (shortcut.TargetUrl ?? string.Empty),
                UseShellExecute = true
            };

            Process.Start(startInfo);

            ExternalWindowInfo? detected = null;
            for (int attempt = 0; attempt < 12; attempt++)
            {
                await Task.Delay(250);
                detected = WindowCaptureService.FindWindowForShortcut(shortcut);
                if (detected != null)
                {
                    break;
                }
            }

            if (detected == null)
            {
                string procName = WindowCaptureService.ResolveProcessNameForShortcut(shortcut);
                detected = WindowCaptureService.FindWindowByProcess(procName, shortcut.DisplayName);
            }

            if (detected != null)
            {
                WindowCaptureService.RestoreIfMinimized(detected.Handle);
                WindowCaptureService.FocusWindow(detected.Handle);
                SelectedWindowToProject = detected;
                SelectedTargetZone = CmbCaptureTargetZone.SelectedValue is int detectedZone && detectedZone is 1 or 2 ? detectedZone : 0;
                DialogResult = true;
                Close();
            }
            else
            {
                TxtActionStatus.Text = $"Se inició '{shortcut.DisplayName}', pero su ventana no respondió a tiempo. Use 'Transmitir Programa Abierto' cuando cargue.";
                MessageBox.Show(
                    $"Se inició '{shortcut.DisplayName}', pero la ventana principal aún está cargando. Cuando sea visible, puede seleccionarla desde 'Transmitir Programa Abierto' o volver a pulsar 'Proyectar Ahora'.",
                    "Ventana en Carga — UDES Display Control",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"No fue posible iniciar el acceso '{shortcut.DisplayName}':\n\n{ex.Message}",
                "Error al Abrir Acceso — UDES Display Control",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
        finally
        {
            IsEnabled = true;
        }
    }

    private void ShortcutsListBox_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        SmoothScrollHelper.HandlePreviewMouseWheel(sender, e);
    }

    private void BtnClose_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
