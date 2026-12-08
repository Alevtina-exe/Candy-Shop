namespace WEB_453502_OGIENKO.Domain.Entities;

public class AuditLog
{
    public long Id { get; set; }
    public long? UserId { get; set; }
    public string? UserNameSnapshot { get; set; }
    public string Action { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public string? EntityId { get; set; }
    public DateTimeOffset OccurredAt { get; set; } = DateTimeOffset.UtcNow;
    public bool Success { get; set; } = true;
    public string Details { get; set; } = "{}";
    public string? IpAddress { get; set; }
    public AppUser? User { get; set; }
}
