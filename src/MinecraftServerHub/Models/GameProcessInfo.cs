namespace MinecraftServerHub.Models;

public sealed class GameProcessInfo
{
    public bool IsRunning { get; set; }
    public int? ProcessId { get; set; }
    public string ProcessName { get; set; } = "Not detected";
    public string ExecutablePath { get; set; } = "";
    public string CommandLine { get; set; } = "";
    public long MemoryMb { get; set; }
    public DateTime? StartedAt { get; set; }
    public string DisplayStatus => IsRunning ? "Minecraft detected" : "Minecraft not running";
}
