namespace WEB_453502_OGIENKO.Domain.Entities;

public class ShopOrder
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public long? CartId { get; set; }
    public string Status { get; set; } = "PLACED";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public decimal TotalAmount { get; set; }
    public string DeliveryAddress { get; set; } = string.Empty;
    public string ContactPhone { get; set; } = string.Empty;
    public AppUser User { get; set; } = null!;
    public ICollection<ShopOrderItem> Items { get; set; } = new List<ShopOrderItem>();
    public ICollection<OrderStatusHistory> StatusHistory { get; set; } = new List<OrderStatusHistory>();
}
