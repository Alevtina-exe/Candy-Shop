using Npgsql;
using WEB_453502_OGIENKO.API.Abstractions;
using WEB_453502_OGIENKO.Domain.Models;
using WEB_453502_OGIENKO.Infrastructure.Services;

namespace WEB_453502_OGIENKO.API.Features;

public static class AuditEndpoints
{
    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app) => app.MapGet("api/admin/audit", GetAudit)
            .RequireAuthorization("admin").WithName("GetAuditLog").WithTags("Audit");
    }

    private static async Task<IResult> GetAudit(DateTimeOffset? from, DateTimeOffset? to, long? userId,
        string? action, int pageNo, int pageSize, NpgsqlDataSource data, CurrentAppUserAccessor userAccessor,
        CancellationToken ct)
    {
        var actor = await userAccessor.GetOrCreateAsync(ct);
        if (actor is null || !actor.IsActive) return Results.Unauthorized();

        pageNo = Math.Max(pageNo, 1);
        pageSize = Math.Clamp(pageSize, 1, 200);
        var predicates = new List<string>();
        var values = new List<object>();
        void AddFilter(string predicate, object value)
        {
            values.Add(value);
            predicates.Add(predicate.Replace("?", $"${values.Count}", StringComparison.Ordinal));
        }

        if (from is not null) AddFilter("occurred_at >= ?", from.Value);
        if (to is not null) AddFilter("occurred_at < ?", to.Value);
        if (userId is not null) AddFilter("user_id = ?", userId.Value);
        if (!string.IsNullOrWhiteSpace(action)) AddFilter("action = ?", action.Trim());

        var where = predicates.Count == 0 ? "TRUE" : string.Join(" AND ", predicates);
        var offsetParameter = values.Count + 1;
        var limitParameter = values.Count + 2;
        await using var cmd = data.CreateCommand($"""
            SELECT id, occurred_at, user_name_snapshot, action, entity_type, entity_id,
                   success, details::text, ip_address
            FROM audit_log
            WHERE {where}
            ORDER BY occurred_at DESC, id DESC
            OFFSET ${offsetParameter} LIMIT ${limitParameter}
            """);
        foreach (var value in values) cmd.Parameters.AddWithValue(value);
        cmd.Parameters.AddWithValue((pageNo - 1) * pageSize);
        cmd.Parameters.AddWithValue(pageSize);

        var rows = new List<AuditLogSummary>();
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            rows.Add(new AuditLogSummary
            {
                Id = reader.GetInt64(0), OccurredAt = reader.GetFieldValue<DateTimeOffset>(1),
                UserName = reader.IsDBNull(2) ? null : reader.GetString(2), Action = reader.GetString(3),
                EntityType = reader.GetString(4), EntityId = reader.IsDBNull(5) ? null : reader.GetString(5),
                Success = reader.GetBoolean(6), Details = reader.GetString(7),
                IpAddress = reader.IsDBNull(8) ? null : reader.GetString(8)
            });
        }
        return Results.Ok(rows);
    }
}
