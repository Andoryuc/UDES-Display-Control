using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace UDES.DisplayControl.Installer;

public partial class MainWindow : Window
{
    private const string RunSubKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string RunValueName = "UDESDisplayControl";
    private const string UninstallSubKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\UDESDisplayControl";
    private const string EmbeddedPayloadZipResourceName = "AppPayload.zip";
    private const string EmbeddedIconResourceName = "app_icon.ico";

    private int _currentStep = 1;
    private bool _isInstalling;
    private string _installedExePath = string.Empty;

    public MainWindow()
    {
        InitializeComponent();
        LoadBrandLogos();

        TxtInstallPath.Text = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "UDES Display Control");

        UpdateStepVisuals();
    }

    private void LoadBrandLogos()
    {
        ImgHeaderLogo.Source = TryLoadPackImage("logo_udes_blanco.png");
        ImgEscudo.Source = TryLoadPackImage("escudo_udes.png");
        ImgFooterLogo.Source = TryLoadPackImage("logo_udes_color.png");
    }

    private static ImageSource? TryLoadPackImage(string fileName)
    {
        try
        {
            var uri = new Uri($"pack://application:,,,/Assets/{fileName}", UriKind.Absolute);
            var streamInfo = Application.GetResourceStream(uri);
            if (streamInfo == null)
            {
                return null;
            }

            using var stream = streamInfo.Stream;
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.StreamSource = stream;
            bmp.EndInit();
            bmp.Freeze();
            return bmp;
        }
        catch
        {
            return null;
        }
    }

    private void UpdateStepVisuals()
    {
        PanelStep1.Visibility = _currentStep == 1 ? Visibility.Visible : Visibility.Collapsed;
        PanelStep2.Visibility = _currentStep == 2 ? Visibility.Visible : Visibility.Collapsed;
        PanelStep3.Visibility = _currentStep == 3 ? Visibility.Visible : Visibility.Collapsed;
        PanelStep4.Visibility = _currentStep == 4 ? Visibility.Visible : Visibility.Collapsed;

        UpdateStepDot(StepDot1, null, _currentStep >= 1);
        UpdateStepDot(StepDot2, StepDot2Text, _currentStep >= 2);
        UpdateStepDot(StepDot3, StepDot3Text, _currentStep >= 3);
        UpdateStepDot(StepDot4, StepDot4Text, _currentStep >= 4);

        TxtHeaderSubtitle.Text = _currentStep switch
        {
            1 => "Paso 1 de 4: Bienvenida y Autoría del Sistema",
            2 => "Paso 2 de 4: Destino y Opciones del Sistema",
            3 => "Paso 3 de 4: Instalación en Progreso",
            4 => "Paso 4 de 4: Finalización",
            _ => "Asistente de Instalación"
        };

        BtnBack.Visibility = _currentStep == 2 ? Visibility.Visible : Visibility.Collapsed;
        BtnBack.IsEnabled = !_isInstalling;

        if (_currentStep == 1)
        {
            BtnNext.Content = "Siguiente";
            BtnNext.IsEnabled = true;
            BtnCancel.Visibility = Visibility.Visible;
            BtnCancel.IsEnabled = true;
        }
        else if (_currentStep == 2)
        {
            BtnNext.Content = "Instalar";
            BtnNext.IsEnabled = true;
            BtnCancel.Visibility = Visibility.Visible;
            BtnCancel.IsEnabled = true;
        }
        else if (_currentStep == 3)
        {
            BtnNext.Content = "Instalando...";
            BtnNext.IsEnabled = false;
            BtnCancel.Visibility = Visibility.Visible;
            BtnCancel.IsEnabled = false;
        }
        else
        {
            BtnNext.Content = "Finalizar";
            BtnNext.IsEnabled = true;
            BtnCancel.Visibility = Visibility.Collapsed;
        }
    }

    private static void UpdateStepDot(System.Windows.Controls.Border dot, System.Windows.Controls.TextBlock? label, bool isActive)
    {
        var gold = new SolidColorBrush(Color.FromRgb(206, 162, 132));
        var navy = new SolidColorBrush(Color.FromRgb(11, 37, 69));
        var white = Brushes.White;

        dot.Background = isActive ? gold : navy;
        if (label != null)
        {
            label.Foreground = isActive ? navy : white;
        }
    }

    private void BtnBrowseInstallPath_Click(object sender, RoutedEventArgs e)
    {
        using var dialog = new System.Windows.Forms.FolderBrowserDialog
        {
            Description = "Seleccione la carpeta donde se instalará UDES Display Control",
            UseDescriptionForTitle = true,
            ShowNewFolderButton = true,
            SelectedPath = Directory.Exists(TxtInstallPath.Text) ? TxtInstallPath.Text : Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)
        };

        if (dialog.ShowDialog() == System.Windows.Forms.DialogResult.OK && !string.IsNullOrWhiteSpace(dialog.SelectedPath))
        {
            string selected = dialog.SelectedPath.TrimEnd('\\');
            if (!selected.EndsWith("UDES Display Control", StringComparison.OrdinalIgnoreCase))
            {
                selected = Path.Combine(selected, "UDES Display Control");
            }
            TxtInstallPath.Text = selected;
        }
    }

    private void BtnUseLocalAppData_Click(object sender, RoutedEventArgs e)
    {
        TxtInstallPath.Text = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "UDES Display Control");
    }

    private void BtnUseProgramFiles_Click(object sender, RoutedEventArgs e)
    {
        TxtInstallPath.Text = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            "UDES Display Control");
    }

    private void BtnBack_Click(object sender, RoutedEventArgs e)
    {
        if (_currentStep == 2 && !_isInstalling)
        {
            _currentStep = 1;
            UpdateStepVisuals();
        }
    }

    private async void BtnNext_Click(object sender, RoutedEventArgs e)
    {
        if (_currentStep == 1)
        {
            _currentStep = 2;
            UpdateStepVisuals();
            return;
        }

        if (_currentStep == 2)
        {
            string targetDir = TxtInstallPath.Text.Trim();
            if (string.IsNullOrWhiteSpace(targetDir))
            {
                MessageBox.Show(
                    "Por favor ingrese una ruta de instalación válida.",
                    "Ruta Requerida — UDES",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            _currentStep = 3;
            _isInstalling = true;
            UpdateStepVisuals();
            await RunInstallationAsync(
                targetDir,
                createDesktopShortcut: ChkCreateDesktopShortcut.IsChecked == true,
                enableAutoStart: ChkEnableAutoStart.IsChecked == true);
            return;
        }

        if (_currentStep == 4)
        {
            if (ChkLaunchNow.IsChecked == true && !string.IsNullOrWhiteSpace(_installedExePath) && File.Exists(_installedExePath))
            {
                try
                {
                    string installDir = Path.GetDirectoryName(_installedExePath) ?? string.Empty;
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = _installedExePath,
                        WorkingDirectory = installDir,
                        UseShellExecute = true
                    });
                }
                catch (Exception ex)
                {
                    MessageBox.Show(
                        $"La aplicación se instaló correctamente, pero no se pudo iniciar automáticamente:\n\n{ex.Message}",
                        "Aviso de Inicio — UDES",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                }
            }

            Close();
        }
    }

    private void BtnCancel_Click(object sender, RoutedEventArgs e)
    {
        if (_isInstalling)
        {
            return;
        }

        Close();
    }

    private async Task RunInstallationAsync(string targetDir, bool createDesktopShortcut, bool enableAutoStart)
    {
        TxtInstallLog.Clear();
        InstallProgressBar.Value = 5;

        try
        {
            AppendLog("Iniciando proceso de instalación de UDES Display Control...");
            TxtInstallStepStatus.Text = "Deteniendo instancias en ejecución si existen...";
            await Task.Run(StopRunningInstances);
            InstallProgressBar.Value = 15;

            TxtInstallStepStatus.Text = "Creando carpeta de destino...";
            Directory.CreateDirectory(targetDir);
            string assetsDir = Path.Combine(targetDir, "Assets");
            Directory.CreateDirectory(assetsDir);
            await Task.Run(() => CleanLooseRuntimeFiles(targetDir));
            AppendLog($"Carpeta preparada (conservando base de datos y Media en %LocalAppData%): {targetDir}");
            InstallProgressBar.Value = 30;

            TxtInstallStepStatus.Text = "Descomprimiendo paquete completo de aplicación (AppPayload.zip)...";
            string exeDestPath = Path.Combine(targetDir, "UDES.DisplayControl.exe");
            string iconDestPath = Path.Combine(targetDir, "app_icon.ico");
            string iconAssetsDestPath = Path.Combine(assetsDir, "app_icon.ico");

            await Task.Run(() =>
            {
                ExtractAppPayloadZip(targetDir);
                ExtractOrCopyIcon(iconDestPath);
                if (File.Exists(iconDestPath))
                {
                    File.Copy(iconDestPath, iconAssetsDestPath, overwrite: true);
                }
            });

            if (!File.Exists(exeDestPath))
            {
                throw new FileNotFoundException("No se encontró UDES.DisplayControl.exe después de descomprimir AppPayload.zip.", exeDestPath);
            }

            _installedExePath = exeDestPath;
            AppendLog($"Aplicación descomprimida en: {targetDir}");
            if (File.Exists(Path.Combine(targetDir, "UIAutomationProvider.dll")))
            {
                AppendLog("Biblioteca nativa UIAutomationProvider.dll verificada junto al ejecutable.");
            }
            if (File.Exists(iconDestPath))
            {
                AppendLog($"Ícono oficial instalado: {iconDestPath}");
            }
            InstallProgressBar.Value = 58;

            TxtInstallStepStatus.Text = "Copiando módulo desinstalador...";
            string installerDestPath = Path.Combine(targetDir, "UDES.DisplayControl.Installer.exe");
            await Task.Run(() => CopySelfForUninstall(installerDestPath));
            InstallProgressBar.Value = 70;

            string iconForLinks = File.Exists(iconDestPath) ? iconDestPath : exeDestPath;

            if (createDesktopShortcut)
            {
                TxtInstallStepStatus.Text = "Creando acceso directo en el Escritorio...";
                string desktopLink = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                    "UDES Display Control.lnk");
                await Task.Run(() => CreateWindowsShortcut(desktopLink, exeDestPath, iconForLinks));
                AppendLog($"Acceso directo creado en Escritorio: {desktopLink}");
            }

            string startMenuLink = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.Programs),
                "UDES Display Control.lnk");
            await Task.Run(() => CreateWindowsShortcut(startMenuLink, exeDestPath, iconForLinks));
            AppendLog($"Acceso directo creado en Menú Inicio: {startMenuLink}");
            InstallProgressBar.Value = 82;

            TxtInstallStepStatus.Text = "Configurando inicio automático y registro en Windows...";
            ConfigureAutoStart(enableAutoStart, exeDestPath);
            AppendLog(enableAutoStart
                ? "Inicio automático habilitado en HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Run."
                : "Inicio automático omitido según selección del usuario.");

            RegisterUninstallEntry(targetDir, exeDestPath, iconForLinks, installerDestPath);
            AppendLog("Aplicación registrada en Programas y Características (HKCU Uninstall).");
            InstallProgressBar.Value = 100;

            TxtInstallStepStatus.Text = "Instalación completada correctamente.";
            TxtInstallSummary.Text =
                $"Ubicación: {targetDir}\n" +
                $"Ejecutable: {exeDestPath}\n" +
                $"Acceso directo en Escritorio: {(createDesktopShortcut ? "Sí" : "No")}\n" +
                $"Inicio automático con Windows: {(enableAutoStart ? "Activado" : "Desactivado")}";

            await Task.Delay(250);
            _isInstalling = false;
            _currentStep = 4;
            UpdateStepVisuals();
        }
        catch (UnauthorizedAccessException)
        {
            _isInstalling = false;
            _currentStep = 2;
            UpdateStepVisuals();
            MessageBox.Show(
                "No cuenta con permisos de escritura para la carpeta seleccionada (por ejemplo, Program Files requiere ejecutar el instalador como Administrador). Seleccione la carpeta de usuario (%LocalAppData%) o ejecute como Administrador.",
                "Permisos Insuficientes — UDES Display Control",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
        catch (Exception ex)
        {
            _isInstalling = false;
            _currentStep = 2;
            UpdateStepVisuals();
            MessageBox.Show(
                $"Se produjo un error durante la instalación:\n\n{ex.Message}",
                "Error de Instalación — UDES Display Control",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    private void AppendLog(string line)
    {
        if (string.IsNullOrEmpty(TxtInstallLog.Text))
        {
            TxtInstallLog.Text = line;
        }
        else
        {
            TxtInstallLog.AppendText(Environment.NewLine + line);
        }
        TxtInstallLog.ScrollToEnd();
    }

    private static void CleanLooseRuntimeFiles(string targetDir)
    {
        try
        {
            if (!Directory.Exists(targetDir))
            {
                return;
            }

            string[] loosePatterns = { "*.dll", "*.pdb", "*.deps.json", "*.runtimeconfig.json" };
            foreach (string pattern in loosePatterns)
            {
                foreach (string file in Directory.GetFiles(targetDir, pattern, SearchOption.TopDirectoryOnly))
                {
                    try
                    {
                        File.Delete(file);
                    }
                    catch
                    {
                        // Ignorar archivos bloqueados o protegidos
                    }
                }
            }
        }
        catch
        {
            // No bloquear la instalación
        }
    }

    private static void StopRunningInstances()
    {
        foreach (var proc in Process.GetProcessesByName("UDES.DisplayControl"))
        {
            try
            {
                proc.Kill(entireProcessTree: true);
                proc.WaitForExit(2000);
            }
            catch
            {
                // Ignorar si no es posible terminar o ya finalizó
            }
        }
    }

    private static void ExtractAppPayloadZip(string targetDir)
    {
        var assembly = Assembly.GetExecutingAssembly();
        using Stream? resourceStream = assembly.GetManifestResourceStream(EmbeddedPayloadZipResourceName);
        if (resourceStream != null)
        {
            ZipFile.ExtractToDirectory(resourceStream, targetDir, overwriteFiles: true);
            return;
        }

        string baseDir = AppDomain.CurrentDomain.BaseDirectory;
        var candidates = new[]
        {
            Path.Combine(baseDir, "AppPayload.zip"),
            Path.GetFullPath(Path.Combine(baseDir, "..", "..", "..", "AppPayload.zip")),
            Path.GetFullPath(Path.Combine(baseDir, "..", "..", "..", "..", "AppPayload.zip")),
            Path.GetFullPath(Path.Combine(baseDir, "..", "..", "src", "UDES.DisplayControl.Installer", "AppPayload.zip"))
        };

        string? sourceZip = candidates.FirstOrDefault(File.Exists);
        if (string.IsNullOrWhiteSpace(sourceZip))
        {
            throw new FileNotFoundException("No se encontró el paquete AppPayload.zip embebido en el instalador.");
        }

        ZipFile.ExtractToDirectory(sourceZip, targetDir, overwriteFiles: true);
    }

    private static void ExtractOrCopyIcon(string destPath)
    {
        var assembly = Assembly.GetExecutingAssembly();
        using Stream? resourceStream = assembly.GetManifestResourceStream(EmbeddedIconResourceName);
        if (resourceStream != null)
        {
            using var outFile = new FileStream(destPath, FileMode.Create, FileAccess.Write);
            resourceStream.CopyTo(outFile);
            return;
        }

        string baseDir = AppDomain.CurrentDomain.BaseDirectory;
        var candidates = new[]
        {
            Path.Combine(baseDir, "app_icon.ico"),
            Path.GetFullPath(Path.Combine(baseDir, "..", "..", "..", "..", "UDES.DisplayControl", "Assets", "app_icon.ico")),
            Path.GetFullPath(Path.Combine(baseDir, "..", "..", "..", "..", "..", "UDES.DisplayControl", "Assets", "app_icon.ico")),
            Path.GetFullPath(Path.Combine(baseDir, "..", "..", "src", "UDES.DisplayControl", "Assets", "app_icon.ico"))
        };

        string? source = candidates.FirstOrDefault(File.Exists);
        if (!string.IsNullOrWhiteSpace(source))
        {
            File.Copy(source, destPath, overwrite: true);
        }
    }

    private static void CopySelfForUninstall(string destPath)
    {
        try
        {
            string? selfPath = Environment.ProcessPath;
            if (!string.IsNullOrWhiteSpace(selfPath) &&
                File.Exists(selfPath) &&
                !Path.GetFileName(selfPath).Equals("dotnet.exe", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(Path.GetFullPath(selfPath), Path.GetFullPath(destPath), StringComparison.OrdinalIgnoreCase))
            {
                File.Copy(selfPath, destPath, overwrite: true);
            }
        }
        catch
        {
            // No bloquear instalación si no se puede copiar el desinstalador
        }
    }

    private static void CreateWindowsShortcut(string shortcutPath, string targetExePath, string iconPath)
    {
        string? folder = Path.GetDirectoryName(shortcutPath);
        if (!string.IsNullOrWhiteSpace(folder))
        {
            Directory.CreateDirectory(folder);
        }

        Type? shellType = Type.GetTypeFromProgID("WScript.Shell");
        if (shellType == null)
        {
            throw new InvalidOperationException("No está disponible el componente WScript.Shell para generar accesos directos.");
        }

        object? shell = Activator.CreateInstance(shellType);
        if (shell == null)
        {
            return;
        }

        try
        {
            object? shortcut = shellType.InvokeMember(
                "CreateShortcut",
                BindingFlags.InvokeMethod,
                null,
                shell,
                new object[] { shortcutPath });

            if (shortcut == null)
            {
                return;
            }

            try
            {
                Type scType = shortcut.GetType();
                scType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, shortcut, new object[] { targetExePath });
                scType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, shortcut, new object[] { Path.GetDirectoryName(targetExePath) ?? string.Empty });
                scType.InvokeMember("Description", BindingFlags.SetProperty, null, shortcut, new object[] { "UDES Display Control — Sistema de Pantalla Institucional" });
                if (File.Exists(iconPath))
                {
                    scType.InvokeMember("IconLocation", BindingFlags.SetProperty, null, shortcut, new object[] { $"{iconPath},0" });
                }
                scType.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, null);
            }
            finally
            {
                Marshal.FinalReleaseComObject(shortcut);
            }
        }
        finally
        {
            Marshal.FinalReleaseComObject(shell);
        }
    }

    private static void ConfigureAutoStart(bool enable, string exePath)
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RunSubKeyPath, writable: true)
            ?? Registry.CurrentUser.CreateSubKey(RunSubKeyPath, writable: true);
        if (key == null)
        {
            return;
        }

        if (enable)
        {
            key.SetValue(RunValueName, $"\"{exePath}\"", RegistryValueKind.String);
        }
        else if (key.GetValue(RunValueName) != null)
        {
            key.DeleteValue(RunValueName, throwOnMissingValue: false);
        }
    }

    private static void RegisterUninstallEntry(string installDir, string exePath, string iconPath, string installerDestPath)
    {
        using RegistryKey? key = Registry.CurrentUser.CreateSubKey(UninstallSubKeyPath, writable: true);
        if (key == null)
        {
            return;
        }

        string uninstallCommand = File.Exists(installerDestPath)
            ? $"\"{installerDestPath}\" --uninstall"
            : $"cmd /c del /f /q \"{exePath}\"";

        key.SetValue("DisplayName", "UDES Display Control", RegistryValueKind.String);
        key.SetValue("DisplayVersion", "3.8.0", RegistryValueKind.String);
        key.SetValue("Publisher", "Andrés Felipe Castilla Caselles — UDES / CC-Q", RegistryValueKind.String);
        key.SetValue("InstallLocation", installDir, RegistryValueKind.String);
        key.SetValue("DisplayIcon", iconPath, RegistryValueKind.String);
        key.SetValue("UninstallString", uninstallCommand, RegistryValueKind.String);
        key.SetValue("NoModify", 1, RegistryValueKind.DWord);
        key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
    }
}
