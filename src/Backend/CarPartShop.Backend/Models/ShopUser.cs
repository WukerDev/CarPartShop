namespace CarPartShop.Backend.Models;

public class ShopUser
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string ShippingAddress { get; set; } = string.Empty;
    public string PreferredCourier { get; set; } = "InPost Paczkomaty 24/7";
    public string? CompanyNip { get; set; }
    public string Roles { get; set; } = "customer";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
