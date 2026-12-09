namespace MinecraftServerHub.Models;

public sealed class AppSettings
{
    public int MonitorIntervalSeconds { get; set; } = 60;
    public string Language { get; set; } = "English";
    public bool AutoMonitor { get; set; } = true;
}
