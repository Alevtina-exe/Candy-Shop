namespace WEB_453502_OGIENKO.Domain.Entities;

public class ShopOrderItem
{
    public long Id { get; set; }
    public long OrderId { get; set; }
    public int? ProductId { get; set; }
    public string ProductNameSnapshot { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public decimal LineTotal { get; set; }
    public ShopOrder Order { get; set; } = null!;
    public GummiCandy? Product { get; set; }
}
