using System.IO;
using System.Text.Json;

namespace LanNotifier.Services;

/// <summary>Keeps a list in a small JSON file.</summary>
public sealed class JsonStore<T>
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };
    private readonly string _path;

    public JsonStore(string path) => _path = path;

    public List<T> Load()
    {
        try
        {
            if (!File.Exists(_path))
            {
                Save(Array.Empty<T>()); // First run: create the default, empty file.
                return new();
            }
            var items = JsonSerializer.Deserialize<List<T>>(File.ReadAllText(_path), Options);
            return items?.Where(item => item is not null).ToList() ?? new();
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            // Keep a copy of an unreadable file so the next save does not destroy it.
            try { File.Copy(_path, _path + ".bad", overwrite: true); }
            catch (Exception copy) when (copy is IOException or UnauthorizedAccessException) { }
            return new();
        }
    }

    public void Save(IEnumerable<T> items)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_path))!);
        var temporary = _path + ".tmp";
        using (var stream = File.Create(temporary))
        {
            JsonSerializer.Serialize(stream, items, Options);
            stream.Flush(flushToDisk: true); // Survive a shutdown right after saving.
        }
        File.Move(temporary, _path, overwrite: true);
    }
}
