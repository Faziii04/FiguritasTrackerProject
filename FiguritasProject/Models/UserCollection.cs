namespace FiguritasProject.Models;

public class UserCollection
{
    public int UserId { get; set; }
    public int StickerId { get; set; }
    public int Cantidad { get; set; } = 1;

    public User? User { get; set; }
    public Sticker? Sticker { get; set; }
}
