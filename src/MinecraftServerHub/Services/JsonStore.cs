using System.IO;
using System.Text.Json;

namespace MinecraftServerHub.Services;

public sealed class JsonStore<T> where T : class, new()
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };
    private readonly string _path;

    public JsonStore(string fileName)
    {
        var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MinecraftServerHub");
        Directory.CreateDirectory(folder);
        _path = Path.Combine(folder, fileName);
    }

    public T Load()
    {
        try
        {
            if (!File.Exists(_path)) return new T();
            return JsonSerializer.Deserialize<T>(File.ReadAllText(_path), Options) ?? new T();
        }
        catch { return new T(); }
    }

    public void Save(T data)
    {
        var temp = _path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(data, Options));
        File.Move(temp, _path, true);
    }

    public string FilePath => _path;
}
