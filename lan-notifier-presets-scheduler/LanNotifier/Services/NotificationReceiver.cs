using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using LanNotifier.Models;

namespace LanNotifier.Services;

public sealed class NotificationReceiver : IDisposable
{
    private UdpClient? _client;
    private CancellationTokenSource? _cancellation;
    private readonly HashSet<string> _seenMessages = new();
    public event Action<NetworkMessage>? MessageReceived;

    public void Start()
    {
        _cancellation = new CancellationTokenSource();
        _client = new UdpClient();
        _client.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
        _client.Client.Bind(new IPEndPoint(IPAddress.Any, NetworkMessenger.Port));
        _client.EnableBroadcast = true;
        _ = ReceiveLoopAsync(_cancellation.Token);
    }

    private async Task ReceiveLoopAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                var result = await _client!.ReceiveAsync(cancellationToken);
                var message = JsonSerializer.Deserialize<NetworkMessage>(result.Buffer);
                if (message is null || string.IsNullOrWhiteSpace(message.Body) || message.Body.Length > 2000)
                    continue;

                lock (_seenMessages)
                {
                    if (!_seenMessages.Add(message.Id)) continue;
                    if (_seenMessages.Count > 500) _seenMessages.Clear();
                }
                MessageReceived?.Invoke(message);
            }
            catch (OperationCanceledException) { break; }
            catch (ObjectDisposedException) { break; }
            catch (Exception) { /* Ignore malformed network packets and keep listening. */ }
        }
    }

    public void Dispose()
    {
        // Called both by tray Exit and by OnExit, so it must be safe to repeat.
        _cancellation?.Cancel();
        _client?.Dispose();
        _cancellation?.Dispose();
        _cancellation = null;
        _client = null;
    }
}
