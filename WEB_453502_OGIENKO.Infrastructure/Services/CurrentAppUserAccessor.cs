using System.Security.Claims;
using Npgsql;
using WEB_453502_OGIENKO.Domain.Entities;

namespace WEB_453502_OGIENKO.Infrastructure.Services;

public sealed class CurrentAppUserAccessor(NpgsqlDataSource dataSource, IHttpContextAccessor httpContextAccessor)
{
    public async Task<AppUser?> GetOrCreateAsync(CancellationToken cancellationToken = default)
    {
        var principal = httpContextAccessor.HttpContext?.User;
        if (principal?.Identity?.IsAuthenticated != true) return null;
        var subject = principal.FindFirst("sub")?.Value ?? principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrWhiteSpace(subject)) return null;
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        const string sql = "SELECT id,auth_subject,user_name,email,display_name,is_active,created_at,updated_at,password_hash,token_version FROM app_user WHERE auth_subject=$1";
        await using var cmd = new NpgsqlCommand(sql, connection);
        cmd.Parameters.AddWithValue(subject);
        await using var rd = await cmd.ExecuteReaderAsync(cancellationToken);
        if (!await rd.ReadAsync(cancellationToken)) return null;
        return new AppUser
        {
            Id = rd.GetInt64(0), AuthSubject = rd.GetString(1), UserName = rd.GetString(2), Email = rd.GetString(3),
            DisplayName = rd.IsDBNull(4) ? null : rd.GetString(4), IsActive = rd.GetBoolean(5),
            CreatedAt = rd.GetFieldValue<DateTimeOffset>(6), UpdatedAt = rd.GetFieldValue<DateTimeOffset>(7),
            PasswordHash = rd.IsDBNull(8) ? null : rd.GetString(8), TokenVersion = rd.GetInt32(9)
        };
    }
}
