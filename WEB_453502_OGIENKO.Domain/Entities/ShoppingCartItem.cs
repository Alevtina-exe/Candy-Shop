namespace WEB_453502_OGIENKO.Domain.Entities;

public class ShoppingCartItem
{
    public long Id { get; set; }
    public long CartId { get; set; }
    public int ProductId { get; set; }
    public int Quantity { get; set; }
    public DateTimeOffset AddedAt { get; set; } = DateTimeOffset.UtcNow;
    public ShoppingCart Cart { get; set; } = null!;
    public GummiCandy Product { get; set; } = null!;
}
