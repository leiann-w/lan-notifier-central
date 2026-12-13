using LanNotifier.Models;

namespace LanNotifier.Services;

public sealed class PresetLibrary
{
    private readonly JsonStore<MessagePreset> _store;
    private List<MessagePreset> _items;

    public PresetLibrary(string path)
    {
        _store = new(path);
        _items = _store.Load()
            .Where(p => !string.IsNullOrWhiteSpace(p.Name) && !string.IsNullOrWhiteSpace(p.Body))
            .ToList();
    }

    public IReadOnlyList<MessagePreset> Items => _items;

    public MessagePreset? Find(string name) =>
        _items.FirstOrDefault(p => string.Equals(p.Name, name.Trim(), StringComparison.OrdinalIgnoreCase));

    /// <summary>Adds a preset, or replaces the one with the same name.</summary>
    public void Save(string name, string body)
    {
        var preset = new MessagePreset(name.Trim(), body);
        Commit(_items.Where(p => p != Find(preset.Name))
            .Append(preset)
            .OrderBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList());
    }

    public void Delete(string name) => Commit(_items.Where(p => p != Find(name)).ToList());

    // Memory only changes once the file has been written.
    private void Commit(List<MessagePreset> items)
    {
        _store.Save(items);
        _items = items;
    }
}
