using System.IO;
using System.Text.Json;
using System.Security.Cryptography;
using System.Text;
using MinecraftServerHub.Models;

namespace MinecraftServerHub.Services;

public sealed class LocalStore
{
    private readonly string _root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MinecraftServerHub");
    private readonly JsonSerializerOptions _options = new() { WriteIndented = true, PropertyNameCaseInsensitive = true };

    public LocalStore() => Directory.CreateDirectory(_root);

    public AppSettings LoadSettings()
    {
        var settings = Load("settings.json", new AppSettings());
        if (!string.IsNullOrWhiteSpace(settings.AccessToken))
        {
            try { settings.AccessToken = Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(settings.AccessToken), null, DataProtectionScope.CurrentUser)); }
            catch { settings.AccessToken = string.Empty; }
        }
        return settings;
    }
    public List<ServerEntry> LoadServers() => Load("servers.json", new List<ServerEntry>());
    public void SaveSettings(AppSettings value)
    {
        var copy = new AppSettings { Language = value.Language, ApiBaseUrl = value.ApiBaseUrl, UserEmail = value.UserEmail, MonitorIntervalSeconds = value.MonitorIntervalSeconds };
        if (!string.IsNullOrWhiteSpace(value.AccessToken))
            copy.AccessToken = Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(value.AccessToken), null, DataProtectionScope.CurrentUser));
        Save("settings.json", copy);
    }
    public void SaveServers(IEnumerable<ServerEntry> value) => Save("servers.json", value.ToList());
    public string DataFolder => _root;

    private T Load<T>(string name, T fallback)
    {
        try
        {
            var path = Path.Combine(_root, name);
            if (!File.Exists(path)) return fallback;
            return JsonSerializer.Deserialize<T>(File.ReadAllText(path), _options) ?? fallback;
        }
        catch { return fallback; }
    }

    private void Save<T>(string name, T value)
    {
        Directory.CreateDirectory(_root);
        var path = Path.Combine(_root, name);
        var temp = path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(value, _options));
        File.Move(temp, path, true);
    }
}
