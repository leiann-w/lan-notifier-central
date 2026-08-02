using System.ComponentModel;
using System.Windows;
using LanNotifier.Models;
using LanNotifier.Services;

namespace LanNotifier;

public partial class MainWindow : Window
{
    public MainWindow() => InitializeComponent();

    private async void SendButton_Click(object sender, RoutedEventArgs e)
    {
        var body = MessageTextBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(body))
        {
            StatusText.Text = "Please enter a notification message.";
            MessageTextBox.Focus();
            return;
        }

        SendButton.IsEnabled = false;
        StatusText.Text = "Sending...";
        try
        {
            await NetworkMessenger.SendAsync(NetworkMessage.Create(body));
            MessageTextBox.Clear();
            StatusText.Text = $"Notification sent at {DateTime.Now:HH:mm}.";
        }
        catch (Exception ex)
        {
            StatusText.Text = $"Could not send the notification: {ex.Message}";
        }
        finally { SendButton.IsEnabled = true; }
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        e.Cancel = true;
        Hide();
    }
}
