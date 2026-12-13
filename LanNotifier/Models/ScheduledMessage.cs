using System.Globalization;
using System.Text.Json.Serialization;

namespace LanNotifier.Models;

public enum RepeatMode { Once, Daily, Weekdays, Weekly }

public sealed class ScheduledMessage
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Body { get; set; } = "";
    public DateTime NextRun { get; set; } // Local time of this computer.
    public RepeatMode Repeat { get; set; }
    public bool Missed { get; set; }      // A one-time message that could not be sent in time.
    public string? Note { get; set; }     // Result of the latest attempt.

    [JsonIgnore]
    public string Summary
    {
        get
        {
            var when = NextRun.ToString("ddd yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
            var text = Body.ReplaceLineEndings(" ");
            if (text.Length > 40) text = text[..40] + "...";
            var note = Note is null ? "" : $"  ({Note})";
            return $"{when} · {Repeat} · {text}{note}";
        }
    }
}
