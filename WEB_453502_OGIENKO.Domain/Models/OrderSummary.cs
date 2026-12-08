namespace WEB_453502_OGIENKO.Domain.Models;

public class OrderSummary
{
    public long Id { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
    public decimal TotalAmount { get; set; }
    public string DeliveryAddress { get; set; } = string.Empty;
    public string ContactPhone { get; set; } = string.Empty;
    public List<OrderLineSummary> Items { get; set; } = new();
}

public class OrderLineSummary
{
    public string ProductName { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public decimal LineTotal { get; set; }
}

public class OrderStatusEventSummary
{
    public string? OldStatus { get; set; }
    public string NewStatus { get; set; } = string.Empty;
    public DateTimeOffset ChangedAt { get; set; }
    public string? UserName { get; set; }
    public string? Comment { get; set; }
}
