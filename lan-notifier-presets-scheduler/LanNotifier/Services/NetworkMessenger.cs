using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text.Json;
using LanNotifier.Models;

namespace LanNotifier.Services;

public static class NetworkMessenger
{
    public const int Port = 45873;

    public static async Task SendAsync(NetworkMessage message)
    {
        var payload = JsonSerializer.SerializeToUtf8Bytes(message);
        using var client = new UdpClient { EnableBroadcast = true };
        client.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.Broadcast, true);

        var endpoints = GetBroadcastAddresses()
            .Append(IPAddress.Broadcast)
            .Distinct()
            .Select(ip => new IPEndPoint(ip, Port));

        var sent = false;
        SocketException? failure = null;
        foreach (var endpoint in endpoints)
        {
            try
            {
                await client.SendAsync(payload, endpoint);
                sent = true;
            }
            catch (SocketException ex) { failure = ex; /* Other adapters can still deliver the message. */ }
        }

        // Report a total failure, so the user sees it and the scheduler retries.
        if (!sent && failure is not null) throw failure;
    }

    private static IEnumerable<IPAddress> GetBroadcastAddresses()
    {
        foreach (var adapter in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (adapter.OperationalStatus != OperationalStatus.Up ||
                adapter.NetworkInterfaceType == NetworkInterfaceType.Loopback)
                continue;

            foreach (var address in adapter.GetIPProperties().UnicastAddresses)
            {
                if (address.Address.AddressFamily != AddressFamily.InterNetwork || address.IPv4Mask is null)
                    continue;

                var ip = address.Address.GetAddressBytes();
                var mask = address.IPv4Mask.GetAddressBytes();
                var broadcast = new byte[4];
                for (var i = 0; i < 4; i++)
                    broadcast[i] = (byte)(ip[i] | ~mask[i]);
                yield return new IPAddress(broadcast);
            }
        }
    }
}
