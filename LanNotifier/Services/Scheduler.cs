using System.Globalization;
using System.IO;
using LanNotifier.Models;

namespace LanNotifier.Services;

/// <summary>
/// Sends messages at set times. Call <see cref="TickAsync"/> regularly from one thread.
/// </summary>
public sealed class Scheduler
{
    /// <summary>How late a message may still be sent, e.g. after sleep or a network drop.</summary>
    public static readonly TimeSpan Grace = TimeSpan.FromMinutes(5);

    private readonly JsonStore<ScheduledMessage> _store;
    private readonly Func<NetworkMessage, Task> _send;
    private readonly Func<DateTime> _now;
    private readonly List<ScheduledMessage> _items;
    private bool _busy;

    public event Action? Changed;

    public Scheduler(string path, Func<NetworkMessage, Task> send, Func<DateTime>? now = null)
    {
        _store = new(path);
        _send = send;
        _now = now ?? (() => DateTime.Now);
        _items = _store.Load().Where(i => !string.IsNullOrWhiteSpace(i.Body)).ToList();
    }

    public IReadOnlyList<ScheduledMessage> Items => _items.OrderBy(i => i.NextRun).ToList();

    public ScheduledMessage Add(string body, DateTime firstRun, RepeatMode repeat)
    {
        if (firstRun <= _now()) throw new ArgumentException("Choose a time in the future.");
        if (repeat == RepeatMode.Weekdays)
            while (IsWeekend(firstRun)) firstRun = firstRun.AddDays(1);

        var item = new ScheduledMessage { Body = body, NextRun = firstRun, Repeat = repeat };
        _items.Add(item);
        try { _store.Save(_items); }
        catch
        {
            _items.Remove(item);
            throw;
        }
        Changed?.Invoke();
        return item;
    }

    public void Remove(string id)
    {
        var item = _items.FirstOrDefault(i => i.Id == id);
        if (item is null) return;
        _items.Remove(item);
        try { _store.Save(_items); }
        catch
        {
            _items.Add(item);
            throw;
        }
        Changed?.Invoke();
    }

    public async Task TickAsync()
    {
        if (_busy) return; // A previous tick is still sending.
        _busy = true;
        try
        {
            var due = _items.Where(i => !i.Missed && i.NextRun <= _now()).OrderBy(i => i.NextRun).ToList();
            var changed = false;
            foreach (var item in due)
            {
                if (!_items.Contains(item)) continue; // Removed while we were sending.
                changed |= await RunAsync(item);
            }
            if (!changed) return;

            try { _store.Save(_items); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // The in-memory schedule is already updated, so nothing is sent twice.
            }
            Changed?.Invoke();
        }
        finally { _busy = false; }
    }

    private async Task<bool> RunAsync(ScheduledMessage item)
    {
        var now = _now();
        if (now - item.NextRun > Grace)
        {
            item.Note = $"missed {Stamp(item.NextRun)}";
            if (item.Repeat == RepeatMode.Once) item.Missed = true;
            else Advance(item, now);
            return true;
        }

        try { await _send(NetworkMessage.Create(item.Body)); }
        catch (Exception)
        {
            // Leave NextRun alone so the next tick retries until the grace period ends.
            const string retrying = "send failed, retrying";
            if (item.Note == retrying) return false;
            item.Note = retrying;
            return true;
        }

        if (item.Repeat == RepeatMode.Once) _items.Remove(item);
        else
        {
            item.Note = $"last sent {Stamp(now)}";
            Advance(item, now);
        }
        return true;
    }

    // Moves a repeating message to its first slot after 'now', skipping any that were missed.
    private static void Advance(ScheduledMessage item, DateTime now)
    {
        var step = item.Repeat == RepeatMode.Weekly ? 7 : 1;
        do item.NextRun = item.NextRun.AddDays(step);
        while (item.NextRun <= now || (item.Repeat == RepeatMode.Weekdays && IsWeekend(item.NextRun)));
    }

    private static bool IsWeekend(DateTime date) =>
        date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;

    private static string Stamp(DateTime date) => date.ToString("MM-dd HH:mm", CultureInfo.InvariantCulture);
}
