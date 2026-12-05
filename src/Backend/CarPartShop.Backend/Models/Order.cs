namespace CarPartShop.Backend.Models;

public class Order
{
    public int Id { get; set; }
    public string UserId { get; set; } = "guest";
    public string CustomerName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string ShippingAddress { get; set; } = string.Empty;
    public string? BuyerNip { get; set; }
    public string Status { get; set; } = "Created";
    public decimal ShippingCost { get; set; }
    public decimal TotalPrice { get; set; }
    public string PaymentMethod { get; set; } = "Card";
    public string? TransactionId { get; set; }
    public string ReturnStatus { get; set; } = "None";
    public string? ReturnReason { get; set; }
    public string? ReturnComments { get; set; }
    public string? TrackingNumber { get; set; }
    public string? CourierName { get; set; }
    public string? DiscountCode { get; set; }
    public decimal DiscountAmount { get; set; }
    public string? InvoiceNumber { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
    public ICollection<ReturnRequest> Returns { get; set; } = new List<ReturnRequest>();
}
