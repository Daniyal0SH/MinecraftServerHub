namespace MinecraftServerHub.Models;

public sealed class ResourceEntry
{
    public string Id { get; set; } = "";
    public string Title { get; set; } = "";
    public string Type { get; set; } = "schematic";
    public string TypeDisplay { get; set; } = "Schematic";
    public string Description { get; set; } = "";
    public string Version { get; set; } = "";
    public string Author { get; set; } = "";
    public string FileName { get; set; } = "";
    public string DownloadUrl { get; set; } = "";
    public DateTime? CreatedAt { get; set; }
    public long FileSize { get; set; }
}
