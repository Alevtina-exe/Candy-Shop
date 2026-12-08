namespace WEB_453502_OGIENKO.Domain.Entities;

public class ShoppingCart
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public string Status { get; set; } = "ACTIVE";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public AppUser User { get; set; } = null!;
    public ICollection<ShoppingCartItem> Items { get; set; } = new List<ShoppingCartItem>();
}
