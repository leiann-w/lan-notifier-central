using System.Windows;
using System.Windows.Threading;
using LanNotifier.Models;

namespace LanNotifier;

public partial class NotificationWindow : Window
{
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(12) };

    public NotificationWindow(NetworkMessage message)
    {
        InitializeComponent();
        BodyText.Text = message.Body;
        SenderText.Text = message.Sender;
        TimeText.Text = message.SentAt.ToLocalTime().ToString("HH:mm");
        Loaded += (_, _) => PositionAtBottomRight();
        _timer.Tick += (_, _) => Close();
        _timer.Start();
    }

    private void PositionAtBottomRight()
    {
        var area = SystemParameters.WorkArea;
        Left = area.Right - ActualWidth - 18;
        Top = area.Bottom - ActualHeight - 18;
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    protected override void OnClosed(EventArgs e)
    {
        _timer.Stop();
        base.OnClosed(e);
    }
}
