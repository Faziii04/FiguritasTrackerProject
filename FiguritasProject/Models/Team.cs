namespace FiguritasProject.Models;

public class Team
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Country { get; set; }
    public string? FifaGroup { get; set; }

    public override string ToString() => Name;
}
