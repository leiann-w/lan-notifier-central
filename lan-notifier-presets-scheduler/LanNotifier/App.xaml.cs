using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using LanNotifier.Services;

namespace LanNotifier;

public partial class App : System.Windows.Application
{
    private Mutex? _singleInstance;
    private NotificationReceiver? _receiver;
    private System.Windows.Forms.NotifyIcon? _trayIcon;
    private PresetLibrary? _presets;
    private Scheduler? _scheduler;
    private readonly DispatcherTimer _scheduleTimer = new() { Interval = TimeSpan.FromSeconds(1) };

    protected override void OnStartup(StartupEventArgs e)
    {
        if (!TryBecomeSingleInstance())
        {
            Shutdown();
            return;
        }

        base.OnStartup(e);
        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        StartupService.EnsureEnabled();
        CreateTrayIcon();

        _receiver = new NotificationReceiver();
        _receiver.MessageReceived += message => Dispatcher.Invoke(() =>
        {
            var popup = new NotificationWindow(message);
            popup.Show();
        });
        _receiver.Start();

        var dataFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "LanNotifier");
        _presets = new PresetLibrary(Path.Combine(dataFolder, "presets.json"));
        _scheduler = new Scheduler(Path.Combine(dataFolder, "schedules.json"), NetworkMessenger.SendAsync);
        _scheduleTimer.Tick += async (_, _) => await _scheduler.TickAsync();
        _scheduleTimer.Start(); // Runs in the tray too, not only while the window is open.

        var window = new MainWindow(_presets, _scheduler);
        MainWindow = window;
        if (!e.Args.Contains("--startup", StringComparer.OrdinalIgnoreCase))
            window.Show();
    }

    private bool TryBecomeSingleInstance()
    {
        _singleInstance = new Mutex(true, "LanNotifier-SingleInstance-2A7D", out var createdNew);
        if (createdNew) return true;

        var currentProcess = Process.GetCurrentProcess();
        var otherInstances = Process.GetProcessesByName(currentProcess.ProcessName)
            .Where(process => process.Id != currentProcess.Id)
            .ToArray();

        var runningPath = otherInstances
            .Select(TryGetProcessPath)
            .FirstOrDefault(path => !string.IsNullOrWhiteSpace(path));
        var details = runningPath is null
            ? "Another instance is running in the background, possibly in the system tray."
            : $"Another instance is running in the background:\n\n{runningPath}";

        var result = System.Windows.MessageBox.Show(
            $"{details}\n\nClose the existing instance and start this one?",
            "LAN Notifier",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (result != MessageBoxResult.Yes) return false;

        foreach (var process in otherInstances)
        {
            try
            {
                process.Kill(entireProcessTree: true);
                process.WaitForExit(3000);
            }
            catch
            {
                // If Windows denies access, the mutex check below will fail safely.
            }
            finally
            {
                process.Dispose();
            }
        }

        _singleInstance.Dispose();
        _singleInstance = new Mutex(true, "LanNotifier-SingleInstance-2A7D", out createdNew);
        if (createdNew) return true;

        System.Windows.MessageBox.Show(
            "The existing instance could not be closed. Exit it from the system tray or Task Manager and try again.",
            "LAN Notifier",
            MessageBoxButton.OK,
            MessageBoxImage.Warning);
        return false;
    }

    private static string? TryGetProcessPath(Process process)
    {
        try { return process.MainModule?.FileName; }
        catch { return null; }
    }

    private void CreateTrayIcon()
    {
        var menu = new System.Windows.Forms.ContextMenuStrip();
        menu.Items.Add("Open", null, (_, _) => Dispatcher.Invoke(ShowMainWindow));
        menu.Items.Add("Exit", null, (_, _) => Dispatcher.Invoke(ExitApplication));

        _trayIcon = new System.Windows.Forms.NotifyIcon
        {
            Icon = System.Drawing.SystemIcons.Information,
            Text = "LAN Notifier",
            Visible = true,
            ContextMenuStrip = menu
        };
        _trayIcon.DoubleClick += (_, _) => Dispatcher.Invoke(ShowMainWindow);
    }

    private void ShowMainWindow()
    {
        if (MainWindow is null) return; // Still starting up.
        MainWindow.Show();
        MainWindow.WindowState = WindowState.Normal;
        MainWindow.Activate();
    }

    private void ExitApplication()
    {
        _scheduleTimer.Stop();
        _receiver?.Dispose();
        if (_trayIcon is not null)
        {
            _trayIcon.Visible = false;
            _trayIcon.Dispose();
        }
        Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _receiver?.Dispose();
        _trayIcon?.Dispose();
        _singleInstance?.Dispose();
        base.OnExit(e);
    }
}
