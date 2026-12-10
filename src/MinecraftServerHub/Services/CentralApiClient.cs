using System.Net.Http.Headers;
using System.IO;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using MinecraftServerHub.Models;

namespace MinecraftServerHub.Services;

public sealed class CentralApiClient : IDisposable
{
    private readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(20) };
    private readonly JsonSerializerOptions _json = new() { PropertyNameCaseInsensitive = true };
    private string _baseUrl;
    private string _token;

    public CentralApiClient(string baseUrl, string token)
    {
        _baseUrl = Normalize(baseUrl);
        _token = token;
    }

    public void Configure(string baseUrl, string token) { _baseUrl = Normalize(baseUrl); _token = token; }
    public bool IsConfigured => Uri.TryCreate(_baseUrl, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.IsLoopback);
    public bool HasToken => !string.IsNullOrWhiteSpace(_token);

    public async Task<List<ServerEntry>> GetServersAsync(CancellationToken token = default)
    {
        using var response = await _http.GetAsync(Url("servers"), token);
        response.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(token));
        EnsureSuccess(doc.RootElement);
        return doc.RootElement.GetProperty("data").Deserialize<List<ServerEntry>>(_json) ?? new();
    }

    public async Task<List<ResourceEntry>> GetResourcesAsync(string type, CancellationToken token = default)
    {
        using var response = await _http.GetAsync(Url($"resources?type={Uri.EscapeDataString(type)}"), token);
        response.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(token));
        EnsureSuccess(doc.RootElement);
        return doc.RootElement.GetProperty("data").Deserialize<List<ResourceEntry>>(_json) ?? new();
    }

    public async Task<string> LoginAsync(string email, string password, bool register, CancellationToken token = default)
    {
        var route = register ? "auth/register" : "auth/login";
        using var response = await _http.PostAsJsonAsync(Url(route), new { email, password }, token);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(token));
        EnsureSuccess(doc.RootElement);
        return doc.RootElement.GetProperty("data").GetProperty("token").GetString() ?? throw new InvalidOperationException("The API did not return an access token.");
    }

    public async Task SubmitServerAsync(ServerEntry server, CancellationToken token = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, Url("servers"))
        {
            Content = JsonContent.Create(new { name = server.Name, host = server.Host, port = server.Port, edition = server.Edition, description = server.Description, country = server.Country })
        };
        AddAuth(request);
        using var response = await _http.SendAsync(request, token);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(token));
        EnsureSuccess(doc.RootElement);
    }

    public async Task DownloadResourceAsync(ResourceEntry resource, string destinationPath, CancellationToken token = default)
    {
        var target = Uri.TryCreate(resource.DownloadUrl, UriKind.Absolute, out var absolute)
            ? absolute.ToString()
            : Url(resource.DownloadUrl);
        using var response = await _http.GetAsync(target, HttpCompletionOption.ResponseHeadersRead, token);
        response.EnsureSuccessStatusCode();
        await using var source = await response.Content.ReadAsStreamAsync(token);
        await using var destination = File.Create(destinationPath);
        await source.CopyToAsync(destination, token);
    }

    public async Task SubmitResourceAsync(string title, string type, string description, string version, string filePath, CancellationToken token = default)
    {
        using var form = new MultipartFormDataContent();
        form.Add(new StringContent(title), "title");
        form.Add(new StringContent(type), "type");
        form.Add(new StringContent(description), "description");
        form.Add(new StringContent(version), "version");
        var fileStream = File.OpenRead(filePath);
        using var fileContent = new StreamContent(fileStream);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        form.Add(fileContent, "file", Path.GetFileName(filePath));
        using var request = new HttpRequestMessage(HttpMethod.Post, Url("resources")) { Content = form };
        AddAuth(request);
        using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(token));
        EnsureSuccess(doc.RootElement);
    }

    private void AddAuth(HttpRequestMessage request)
    {
        if (!string.IsNullOrWhiteSpace(_token)) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _token);
    }

    private string Url(string path)
    {
        if (!IsConfigured) throw new InvalidOperationException("Configure a valid HTTPS central API URL first.");
        return _baseUrl + "/" + path.TrimStart('/');
    }

    private static string Normalize(string value) => (value ?? "").Trim().TrimEnd('/');

    private static void EnsureSuccess(JsonElement root)
    {
        if (root.TryGetProperty("success", out var success) && success.ValueKind == JsonValueKind.True) return;
        var message = root.TryGetProperty("message", out var msg) ? msg.GetString() : "Central API request failed.";
        throw new InvalidOperationException(message ?? "Central API request failed.");
    }

    public void Dispose() => _http.Dispose();
}
