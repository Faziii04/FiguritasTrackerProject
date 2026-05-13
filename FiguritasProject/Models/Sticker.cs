namespace FiguritasProject.Models;

public class Sticker
{
    public int Id { get; set; }
    public string PlayerName { get; set; } = string.Empty;
    public string? Position { get; set; }
    public int TeamId { get; set; }
    public Team? Team { get; set; }
}
