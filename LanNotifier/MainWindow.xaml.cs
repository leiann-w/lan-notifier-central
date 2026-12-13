using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Windows;
using LanNotifier.Models;
using LanNotifier.Services;

namespace LanNotifier;

public partial class MainWindow : Window
{
    private readonly PresetLibrary _presets;
    private readonly Scheduler _scheduler;

    public MainWindow(PresetLibrary presets, Scheduler scheduler)
    {
        InitializeComponent();
        _presets = presets;
        _scheduler = scheduler;

        RepeatBox.ItemsSource = Enum.GetValues<RepeatMode>();
        RepeatBox.SelectedItem = RepeatMode.Once;
        var suggested = DateTime.Now.AddHours(1);
        SchedulePicker.SelectedDate = suggested.Date;
        ScheduleTimeBox.Text = suggested.ToString("HH:mm", CultureInfo.InvariantCulture);

        RefreshPresets();
        RefreshSchedule();
        _scheduler.Changed += RefreshSchedule;
    }

    private async void SendButton_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetMessage(out var body)) return;

        SendButton.IsEnabled = false;
        StatusText.Text = "Sending...";
        try
        {
            await NetworkMessenger.SendAsync(NetworkMessage.Create(body));
            MessageTextBox.Clear();
            PresetBox.SelectedItem = null; // So the same preset can be picked again.
            PresetBox.Text = "";
            StatusText.Text = $"Notification sent at {DateTime.Now:HH:mm}.";
        }
        catch (Exception ex)
        {
            StatusText.Text = $"Could not send the notification: {ex.Message}";
        }
        finally { SendButton.IsEnabled = true; }
    }

    private void PresetBox_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (PresetBox.SelectedItem is MessagePreset preset)
            MessageTextBox.Text = preset.Body;
    }

    private void SavePresetButton_Click(object sender, RoutedEventArgs e)
    {
        var name = PresetBox.Text.Trim();
        if (name.Length == 0)
        {
            StatusText.Text = "Type a name in the Preset box first.";
            PresetBox.Focus();
            return;
        }
        if (!TryGetMessage(out var body)) return;

        var existing = _presets.Find(name);
        if (existing is not null && !Confirm($"Replace the preset \"{existing.Name}\"?")) return;

        TrySave(() =>
        {
            _presets.Save(name, body);
            RefreshPresets();
            PresetBox.SelectedItem = _presets.Find(name);
            StatusText.Text = $"Preset \"{name}\" saved.";
        });
    }

    private void DeletePresetButton_Click(object sender, RoutedEventArgs e)
    {
        var preset = _presets.Find(PresetBox.Text);
        if (preset is null)
        {
            StatusText.Text = "Choose a preset to delete.";
            return;
        }
        if (!Confirm($"Delete the preset \"{preset.Name}\"?")) return;

        TrySave(() =>
        {
            _presets.Delete(preset.Name);
            RefreshPresets();
            PresetBox.Text = "";
            StatusText.Text = $"Preset \"{preset.Name}\" deleted.";
        });
    }

    private void ScheduleButton_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetMessage(out var body)) return;

        if (SchedulePicker.SelectedDate is not DateTime date ||
            !TimeOnly.TryParseExact(ScheduleTimeBox.Text.Trim(), new[] { "H:mm", "HH:mm" },
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var time))
        {
            StatusText.Text = "Choose a date and enter the time as HH:mm, for example 14:30.";
            return;
        }

        TrySave(() =>
        {
            var item = _scheduler.Add(body, date.Date + time.ToTimeSpan(), RepeatBox.SelectedItem is RepeatMode mode ? mode : RepeatMode.Once);
            StatusText.Text = $"Scheduled for {item.NextRun:yyyy-MM-dd HH:mm}.";
        });
    }

    private void RemoveScheduleButton_Click(object sender, RoutedEventArgs e)
    {
        if (ScheduleList.SelectedValue is not string id)
        {
            StatusText.Text = "Select a scheduled message to remove.";
            return;
        }

        TrySave(() =>
        {
            _scheduler.Remove(id);
            StatusText.Text = "Scheduled message removed.";
        });
    }

    private bool TryGetMessage(out string body)
    {
        body = MessageTextBox.Text.Trim();
        if (body.Length > 0) return true;

        StatusText.Text = "Please enter a notification message.";
        MessageTextBox.Focus();
        return false;
    }

    private void TrySave(Action action)
    {
        try { action(); }
        catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException)
        {
            StatusText.Text = ex.Message;
        }
    }

    private static bool Confirm(string question) =>
        System.Windows.MessageBox.Show(question, "LAN Notifier", MessageBoxButton.YesNo,
            MessageBoxImage.Question) == MessageBoxResult.Yes;

    private void RefreshPresets() => PresetBox.ItemsSource = _presets.Items;

    private void RefreshSchedule()
    {
        var selected = ScheduleList.SelectedValue;
        ScheduleList.ItemsSource = _scheduler.Items;
        ScheduleList.SelectedValue = selected;
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        e.Cancel = true;
        Hide();
    }
}
