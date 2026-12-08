namespace WEB_453502_OGIENKO.Domain.Entities;

public class UserRole
{
    public long UserId { get; set; }
    public long RoleId { get; set; }
    public long? AssignedBy { get; set; }
    public DateTimeOffset AssignedAt { get; set; } = DateTimeOffset.UtcNow;
    public AppUser User { get; set; } = null!;
    public AppRole Role { get; set; } = null!;
}
