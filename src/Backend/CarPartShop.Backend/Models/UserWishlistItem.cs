namespace CarPartShop.Backend.Models;

public class UserWishlistItem
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public int CarPartId { get; set; }
    public CarPart? CarPart { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
