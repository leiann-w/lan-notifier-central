using Microsoft.Win32;

namespace LanNotifier.Services;

public static class StartupService
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string AppName = "LanNotifier";

    public static void EnsureEnabled()
    {
        try
        {
            var executable = Environment.ProcessPath;
            if (string.IsNullOrWhiteSpace(executable)) return;
            using var key = Registry.CurrentUser.OpenSubKey(RunKey, writable: true);
            key?.SetValue(AppName, $"\"{executable}\" --startup");
        }
        catch { /* Startup registration should never prevent the app from opening. */ }
    }
}
