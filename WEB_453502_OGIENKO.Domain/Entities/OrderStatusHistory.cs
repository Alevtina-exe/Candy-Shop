namespace WEB_453502_OGIENKO.Domain.Entities;

public class OrderStatusHistory
{
    public long Id { get; set; }
    public long OrderId { get; set; }
    public string? OldStatus { get; set; }
    public string NewStatus { get; set; } = string.Empty;
    public DateTimeOffset ChangedAt { get; set; } = DateTimeOffset.UtcNow;
    public long? ChangedByUserId { get; set; }
    public string? ChangedByNameSnapshot { get; set; }
    public string? Comment { get; set; }
    public ShopOrder Order { get; set; } = null!;
    public AppUser? ChangedByUser { get; set; }
}
