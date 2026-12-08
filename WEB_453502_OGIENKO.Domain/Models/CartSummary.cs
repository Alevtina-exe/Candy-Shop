namespace WEB_453502_OGIENKO.Domain.Models;

public class CartSummary
{
    public long Id { get; set; }
    public List<CartLineSummary> Items { get; set; } = new();
    public int Count => Items.Sum(x => x.Quantity);
    public decimal TotalPrice => Items.Sum(x => x.LineTotal);
}

public class CartLineSummary
{
    public int ProductId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? Image { get; set; }
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public decimal LineTotal => UnitPrice * Quantity;
}
