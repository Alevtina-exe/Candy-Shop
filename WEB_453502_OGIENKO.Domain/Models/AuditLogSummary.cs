namespace WEB_453502_OGIENKO.Domain.Models;

public class AuditLogSummary
{
    public long Id { get; set; }
    public DateTimeOffset OccurredAt { get; set; }
    public string? UserName { get; set; }
    public string Action { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public string? EntityId { get; set; }
    public bool Success { get; set; }
    public string Details { get; set; } = "{}";
    public string? IpAddress { get; set; }
}
