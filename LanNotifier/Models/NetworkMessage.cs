namespace LanNotifier.Models;

public sealed record NetworkMessage(string Id, string Sender, string Body, DateTimeOffset SentAt)
{
    public static NetworkMessage Create(string body) => new(
        Guid.NewGuid().ToString("N"),
        $"{Environment.UserName} ({Environment.MachineName})",
        body,
        DateTimeOffset.Now);
}
