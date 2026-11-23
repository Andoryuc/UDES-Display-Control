using System.Diagnostics;
using System.IO;
using Microsoft.Win32;

namespace UDES.DisplayControl.Services;

public static class StartupRegistryService
{
    private const string RunSubKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "UDESDisplayControl";

    public static bool IsAutoStartEnabled()
    {
        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RunSubKeyPath, writable: false);
            var raw = key?.GetValue(ValueName) as string;
            return !string.IsNullOrWhiteSpace(raw);
        }
        catch
        {
            return false;
        }
    }

    public static void SetAutoStart(bool enabled)
    {
        try
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RunSubKeyPath, writable: true)
                ?? Registry.CurrentUser.CreateSubKey(RunSubKeyPath, writable: true);

            if (key == null)
            {
                return;
            }

            if (enabled)
            {
                string exePath = ResolveExecutablePath();
                if (!string.IsNullOrWhiteSpace(exePath))
                {
                    key.SetValue(ValueName, $"\"{exePath}\"", RegistryValueKind.String);
                }
            }
            else
            {
                if (key.GetValue(ValueName) != null)
                {
                    key.DeleteValue(ValueName, throwOnMissingValue: false);
                }
            }
        }
        catch
        {
            // Ignorar si existen políticas restrictivas en el registro
        }
    }

    private static string ResolveExecutablePath()
    {
        string? processPath = Environment.ProcessPath;
        if (!string.IsNullOrWhiteSpace(processPath) &&
            !Path.GetFileName(processPath).Equals("dotnet.exe", StringComparison.OrdinalIgnoreCase))
        {
            return processPath;
        }

        string candidateExe = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "UDES.DisplayControl.exe");
        if (File.Exists(candidateExe))
        {
            return candidateExe;
        }

        return Process.GetCurrentProcess().MainModule?.FileName ?? candidateExe;
    }
}
