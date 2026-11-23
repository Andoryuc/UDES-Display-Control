using System.Diagnostics;
using System.IO;
using System.Windows;
using Microsoft.Win32;

namespace UDES.DisplayControl.Installer;

public partial class App : Application
{
    private const string RunSubKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string UninstallSubKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\UDESDisplayControl";
    private const string RunValueName = "UDESDisplayControl";

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        if (e.Args.Any(a => string.Equals(a, "--uninstall", StringComparison.OrdinalIgnoreCase)))
        {
            RunUninstallFlow();
            Shutdown(0);
            return;
        }

        var window = new MainWindow();
        MainWindow = window;
        window.Show();
    }

    private static void RunUninstallFlow()
    {
        var answer = MessageBox.Show(
            "¿Desea desinstalar UDES Display Control de este equipo? Se eliminarán los accesos directos y la entrada de inicio automático.",
            "Desinstalar UDES Display Control",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (answer != MessageBoxResult.Yes)
        {
            return;
        }

        try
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
                    // Continuar si el proceso ya cerró o requiere privilegios
                }
            }

            string? installLocation = null;
            using (var uninstallKey = Registry.CurrentUser.OpenSubKey(UninstallSubKeyPath, writable: false))
            {
                installLocation = uninstallKey?.GetValue("InstallLocation") as string;
            }

            using (var runKey = Registry.CurrentUser.OpenSubKey(RunSubKeyPath, writable: true))
            {
                runKey?.DeleteValue(RunValueName, throwOnMissingValue: false);
            }

            Registry.CurrentUser.DeleteSubKeyTree(UninstallSubKeyPath, throwOnMissingSubKey: false);

            string desktopShortcut = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                "UDES Display Control.lnk");
            if (File.Exists(desktopShortcut))
            {
                File.Delete(desktopShortcut);
            }

            string startMenuShortcut = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.Programs),
                "UDES Display Control.lnk");
            if (File.Exists(startMenuShortcut))
            {
                File.Delete(startMenuShortcut);
            }

            if (!string.IsNullOrWhiteSpace(installLocation) && Directory.Exists(installLocation))
            {
                string installedExe = Path.Combine(installLocation, "UDES.DisplayControl.exe");
                if (File.Exists(installedExe))
                {
                    File.Delete(installedExe);
                }

                string installedIco = Path.Combine(installLocation, "app_icon.ico");
                if (File.Exists(installedIco))
                {
                    File.Delete(installedIco);
                }

                string[] runtimePatterns = { "*.dll", "*.deps.json", "*.runtimeconfig.json" };
                foreach (string pattern in runtimePatterns)
                {
                    foreach (string runtimeFile in Directory.GetFiles(installLocation, pattern, SearchOption.TopDirectoryOnly))
                    {
                        try
                        {
                            File.Delete(runtimeFile);
                        }
                        catch
                        {
                            // Ignorar si algún archivo está en uso
                        }
                    }
                }
            }

            MessageBox.Show(
                "UDES Display Control fue desinstalado correctamente.",
                "Desinstalación Completada — UDES",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"No se pudieron eliminar todos los elementos durante la desinstalación:\n\n{ex.Message}",
                "Aviso de Desinstalación — UDES",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }
}
