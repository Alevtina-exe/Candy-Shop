using System.Text.Json;
using WEB_453502_OGIENKO.Domain.Entities;

namespace WEB_453502_OGIENKO.Infrastructure.Services;

public static class AuditLogFactory
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static AuditLog Create(HttpContext context, AppUser? user, string action,
        string entityType, string? entityId, object? details = null, bool success = true)
    {
        return new AuditLog
        {
            UserId = user?.Id,
            UserNameSnapshot = user?.UserName ?? context.User.Identity?.Name,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            OccurredAt = DateTimeOffset.UtcNow,
            Success = success,
            Details = JsonSerializer.Serialize(details ?? new { }, JsonOptions),
            IpAddress = context.Connection.RemoteIpAddress?.ToString()
        };
    }
}
