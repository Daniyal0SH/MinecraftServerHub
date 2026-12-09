namespace MinecraftServerHub.Models;

public sealed class Waypoint
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "New waypoint";
    public string Dimension { get; set; } = "Overworld";
    public int X { get; set; }
    public int Y { get; set; }
    public int Z { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public string Coordinates => $"X: {X}   Y: {Y}   Z: {Z}";
}
