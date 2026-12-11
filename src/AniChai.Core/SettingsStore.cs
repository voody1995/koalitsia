using System.Text.Json;
using System.Text.Json.Serialization;

namespace AniChai.Core;

public class SettingsStore
{
    static readonly JsonSerializerOptions Opt = new() { WriteIndented = true, Converters = { new JsonStringEnumConverter() } };
    readonly string _path;
    public SettingsStore(string path) => _path = path;

    public Settings Load()
    {
        try { return JsonSerializer.Deserialize<Settings>(File.ReadAllText(_path), Opt) ?? Settings.Defaults; }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException or NotSupportedException)
        { return Settings.Defaults; }
    }

    public void Save(Settings s)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        File.WriteAllText(_path, JsonSerializer.Serialize(s, Opt));
    }
}
