namespace MinecraftServerHub.Models;

public sealed class ServerEntry
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = "New server";
    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 25565;
    public string Edition { get; set; } = "Java";
    public string Description { get; set; } = "";
    public string Country { get; set; } = "";
    public string Version { get; set; } = "Unknown";
    public string Motd { get; set; } = "";
    public int? OnlinePlayers { get; set; }
    public int? MaxPlayers { get; set; }
    public long? LatencyMs { get; set; }
    public bool IsOnline { get; set; }
    public bool IsFeatured { get; set; }
    public DateTime? LastChecked { get; set; }
    public string Status => IsOnline ? "Online" : (LastChecked.HasValue ? "Offline" : "Not checked");
    public string StatusLabel { get; set; } = "Not checked";
    public string Address => Port == 25565 ? Host : $"{Host}:{Port}";
    public string PlayersText => OnlinePlayers.HasValue && MaxPlayers.HasValue ? $"{OnlinePlayers}/{MaxPlayers}" : "—";
    public string PingText => IsOnline && LatencyMs.HasValue ? $"{LatencyMs.Value} ms" : "—";
}
