using System.Text.Json;
using Npgsql;
using WEB_453502_OGIENKO.Domain.Entities;

namespace WEB_453502_OGIENKO.Infrastructure.Services;

public static class AuditSql
{
    public static async Task InsertAsync(NpgsqlConnection connection, NpgsqlTransaction? tx, HttpContext context,
        AppUser? user, string action, string entityType, string? entityId, object? details, CancellationToken ct)
    {
        const string sql = "INSERT INTO audit_log(user_id,user_name_snapshot,action,entity_type,entity_id,occurred_at,success,details,ip_address) VALUES($1,$2,$3,$4,$5,CURRENT_TIMESTAMP,TRUE,$6::jsonb,$7)";
        await using var cmd = new NpgsqlCommand(sql, connection, tx);
        cmd.Parameters.AddWithValue((object?)user?.Id ?? DBNull.Value); cmd.Parameters.AddWithValue((object?)user?.UserName ?? context.User.Identity?.Name ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue(action); cmd.Parameters.AddWithValue(entityType); cmd.Parameters.AddWithValue((object?)entityId ?? DBNull.Value);
        cmd.Parameters.AddWithValue(JsonSerializer.Serialize(details ?? new { }, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
        cmd.Parameters.AddWithValue((object?)context.Connection.RemoteIpAddress?.ToString() ?? DBNull.Value);
        await cmd.ExecuteNonQueryAsync(ct);
    }
}
