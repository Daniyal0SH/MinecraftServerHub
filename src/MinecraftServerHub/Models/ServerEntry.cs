namespace MinecraftServerHub.Models;

public sealed class ServerEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "My Server";
    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 25565;
    public string Kind { get; set; } = "Java";
    public string Group { get; set; } = "Personal";
    public string Status { get; set; } = "Not checked";
    public int? OnlinePlayers { get; set; }
    public int? MaxPlayers { get; set; }
    public string Version { get; set; } = "—";
    public string Motd { get; set; } = "";
    public long? LatencyMs { get; set; }
    public DateTime? LastChecked { get; set; }
    public string Address => Port == 25565 ? Host : $"{Host}:{Port}";
    public string PlayersText => OnlinePlayers.HasValue ? $"{OnlinePlayers}/{MaxPlayers?.ToString() ?? "?"}" : "—";
}
