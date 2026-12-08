namespace WEB_453502_OGIENKO.Domain.Entities;

public class AppUser
{
    public long Id { get; set; }
    public string AuthSubject { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? DisplayName { get; set; }
    public string? PasswordHash { get; set; }
    public int TokenVersion { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    public ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
    public ICollection<ShoppingCart> Carts { get; set; } = new List<ShoppingCart>();
    public ICollection<ShopOrder> Orders { get; set; } = new List<ShopOrder>();
}
