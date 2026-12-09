namespace MinecraftServerHub.Models;

public sealed class AppSettings
{
    public string Language { get; set; } = "fa";
    public string ApiBaseUrl { get; set; } = "";
    public string AccessToken { get; set; } = "";
    public string UserEmail { get; set; } = "";
    public int MonitorIntervalSeconds { get; set; } = 60;
}
