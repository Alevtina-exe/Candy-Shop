using System.IdentityModel.Tokens.Jwt;
using System.Net.Mail;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;
using Npgsql;
using WEB_453502_OGIENKO.API.Abstractions;
using WEB_453502_OGIENKO.Domain.Entities;
using WEB_453502_OGIENKO.Infrastructure.Services;

namespace WEB_453502_OGIENKO.API.Features;

public static class AuthEndpoints
{
    private static readonly PasswordHasher<AppUser> PasswordHasher = new();
    private static readonly TimeSpan AccessLifetime = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan RefreshLifetime = TimeSpan.FromDays(30);

    public sealed record RegisterRequest(string UserName, string Email, string Password, string? DisplayName);
    public sealed record LoginRequest(string UserNameOrEmail, string Password);
    public sealed record RefreshRequest(string RefreshToken);
    public sealed record AuthTokenResponse(string TokenType, string AccessToken, string RefreshToken, int ExpiresIn, AuthenticatedUser User);
    public sealed record AuthenticatedUser(long Id, string UserName, string Email, string? DisplayName, IReadOnlyList<string> Roles);

    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            var group = app.MapGroup("api/auth").WithTags("Authentication").RequireRateLimiting("auth");
            group.MapPost("register", Register).WithName("Register");
            group.MapPost("login", Login).WithName("Login");
            group.MapPost("refresh", Refresh).WithName("RefreshToken");
            group.MapPost("logout", Logout).RequireAuthorization().WithName("Logout");
        }
    }

    private static async Task<IResult> Register(RegisterRequest request, HttpContext http, NpgsqlDataSource data,
        IConfiguration configuration, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.UserName) || string.IsNullOrWhiteSpace(request.Email)
            || string.IsNullOrEmpty(request.Password))
            return Results.BadRequest(new { error = "Имя пользователя, email и пароль обязательны." });
        var userName = request.UserName.Trim();
        var email = request.Email.Trim().ToLowerInvariant();
        if (userName.Length is < 3 or > 100 || !MailAddress.TryCreate(email, out _)
            || email.Length > 320 || !IsStrongPassword(request.Password))
            return Results.BadRequest(new { error = "Укажите корректные имя и email. Пароль должен содержать не менее 12 символов, строчные и заглавные буквы и цифру." });

        var user = new AppUser
        {
            AuthSubject = $"local:{Guid.NewGuid():N}",
            UserName = userName,
            Email = email,
            DisplayName = string.IsNullOrWhiteSpace(request.DisplayName) ? userName : request.DisplayName.Trim(),
            IsActive = true
        };
        var hash = PasswordHasher.HashPassword(user, request.Password);

        await using var connection = await data.OpenConnectionAsync(ct);
        await using var tx = await connection.BeginTransactionAsync(ct);
        try
        {
            await using (var insert = new NpgsqlCommand("INSERT INTO app_user(auth_subject,user_name,email,display_name,password_hash,is_active) VALUES($1,$2,$3,$4,$5,TRUE) RETURNING id", connection, tx))
            {
                insert.Parameters.AddWithValue(user.AuthSubject);
                insert.Parameters.AddWithValue(user.UserName);
                insert.Parameters.AddWithValue(user.Email);
                insert.Parameters.AddWithValue(user.DisplayName!);
                insert.Parameters.AddWithValue(hash);
                user.Id = (long)(await insert.ExecuteScalarAsync(ct) ?? 0L);
            }
            await using (var role = new NpgsqlCommand("INSERT INTO user_role(user_id,role_id) SELECT $1,id FROM app_role WHERE name='Customer'", connection, tx))
            {
                role.Parameters.AddWithValue(user.Id);
                if (await role.ExecuteNonQueryAsync(ct) == 0)
                    return Results.Problem("Не настроена роль Customer в базе данных.", statusCode: StatusCodes.Status500InternalServerError);
            }

            var tokens = await CreateTokenPairAsync(connection, tx, user, ["Customer"], http, configuration, ct);
            await AuditSql.InsertAsync(connection, tx, http, user, "USER_REGISTERED", "app_user", user.Id.ToString(), new { user.UserName }, ct);
            await tx.CommitAsync(ct);
            return Results.Ok(tokens);
        }
        catch (PostgresException ex) when (ex.SqlState == "23505")
        {
            return Results.Conflict(new { error = "Пользователь с таким именем или email уже существует." });
        }
    }

    private static async Task<IResult> Login(LoginRequest request, HttpContext http, NpgsqlDataSource data,
        IConfiguration configuration, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.UserNameOrEmail) || string.IsNullOrEmpty(request.Password))
            return Results.Unauthorized();
        await using var connection = await data.OpenConnectionAsync(ct);
        await using var tx = await connection.BeginTransactionAsync(ct);
        AppUser? user;
        await using (var find = new NpgsqlCommand("SELECT id,auth_subject,user_name,email,display_name,password_hash,is_active,token_version FROM app_user WHERE lower(user_name)=lower($1) OR lower(email)=lower($1) LIMIT 1", connection, tx))
        {
            find.Parameters.AddWithValue(request.UserNameOrEmail.Trim());
            await using var reader = await find.ExecuteReaderAsync(ct);
            user = await reader.ReadAsync(ct) ? ReadUser(reader) : null;
        }

        var passwordVerification = user?.PasswordHash is null
            ? PasswordVerificationResult.Failed
            : PasswordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (user is null || !user.IsActive || passwordVerification == PasswordVerificationResult.Failed)
        {
            await AuditSql.InsertAsync(connection, tx, http, null, "USER_LOGIN_FAILED", "app_user", null,
                new { login = request.UserNameOrEmail }, ct);
            await tx.CommitAsync(ct);
            return Results.Unauthorized();
        }

        if (passwordVerification == PasswordVerificationResult.SuccessRehashNeeded)
        {
            var upgradedHash = PasswordHasher.HashPassword(user, request.Password);
            await using var rehash = new NpgsqlCommand("UPDATE app_user SET password_hash=$2,updated_at=CURRENT_TIMESTAMP WHERE id=$1", connection, tx);
            rehash.Parameters.AddWithValue(user.Id);
            rehash.Parameters.AddWithValue(upgradedHash);
            await rehash.ExecuteNonQueryAsync(ct);
        }

        var roles = await ReadRoleNamesAsync(connection, tx, user.Id, ct);
        var tokenPair = await CreateTokenPairAsync(connection, tx, user, roles, http, configuration, ct);
        await AuditSql.InsertAsync(connection, tx, http, user, "USER_LOGIN", "app_user", user.Id.ToString(), null, ct);
        await tx.CommitAsync(ct);
        return Results.Ok(tokenPair);
    }

    private static async Task<IResult> Refresh(RefreshRequest request, HttpContext http, NpgsqlDataSource data,
        IConfiguration configuration, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken)) return Results.Unauthorized();
        var oldHash = HashRefreshToken(request.RefreshToken);
        await using var connection = await data.OpenConnectionAsync(ct);
        await using var tx = await connection.BeginTransactionAsync(ct);

        AppUser? user;
        await using (var find = new NpgsqlCommand("SELECT u.id,u.auth_subject,u.user_name,u.email,u.display_name,u.password_hash,u.is_active,u.token_version FROM auth_refresh_token t JOIN app_user u ON u.id=t.user_id WHERE t.token_hash=$1 AND t.revoked_at IS NULL AND t.expires_at>CURRENT_TIMESTAMP AND u.is_active FOR UPDATE OF t,u", connection, tx))
        {
            find.Parameters.AddWithValue(oldHash);
            await using var reader = await find.ExecuteReaderAsync(ct);
            user = await reader.ReadAsync(ct) ? ReadUser(reader) : null;
        }
        if (user is null) return Results.Unauthorized();

        var roles = await ReadRoleNamesAsync(connection, tx, user.Id, ct);
        var pair = await CreateTokenPairAsync(connection, tx, user, roles, http, configuration, ct);
        await using (var revoke = new NpgsqlCommand("UPDATE auth_refresh_token SET revoked_at=CURRENT_TIMESTAMP,replaced_by_hash=$2,revoked_ip=$3 WHERE token_hash=$1 AND revoked_at IS NULL", connection, tx))
        {
            revoke.Parameters.AddWithValue(oldHash);
            revoke.Parameters.AddWithValue(HashRefreshToken(pair.RefreshToken));
            revoke.Parameters.AddWithValue((object?)http.Connection.RemoteIpAddress?.ToString() ?? DBNull.Value);
            await revoke.ExecuteNonQueryAsync(ct);
        }
        await AuditSql.InsertAsync(connection, tx, http, user, "TOKEN_REFRESHED", "app_user", user.Id.ToString(), null, ct);
        await tx.CommitAsync(ct);
        return Results.Ok(pair);
    }

    private static async Task<IResult> Logout(HttpContext http, NpgsqlDataSource data,
        CurrentAppUserAccessor userAccessor, CancellationToken ct)
    {
        var user = await userAccessor.GetOrCreateAsync(ct);
        if (user is null) return Results.Unauthorized();
        await using var connection = await data.OpenConnectionAsync(ct);
        await using var tx = await connection.BeginTransactionAsync(ct);
        await using (var revoke = new NpgsqlCommand("UPDATE auth_refresh_token SET revoked_at=CURRENT_TIMESTAMP,revoked_ip=$2 WHERE user_id=$1 AND revoked_at IS NULL", connection, tx))
        {
            revoke.Parameters.AddWithValue(user.Id);
            revoke.Parameters.AddWithValue((object?)http.Connection.RemoteIpAddress?.ToString() ?? DBNull.Value);
            await revoke.ExecuteNonQueryAsync(ct);
        }
        await using (var invalidate = new NpgsqlCommand("UPDATE app_user SET token_version=token_version+1,updated_at=CURRENT_TIMESTAMP WHERE id=$1", connection, tx))
        {
            invalidate.Parameters.AddWithValue(user.Id);
            await invalidate.ExecuteNonQueryAsync(ct);
        }
        await AuditSql.InsertAsync(connection, tx, http, user, "USER_LOGOUT", "app_user", user.Id.ToString(), null, ct);
        await tx.CommitAsync(ct);
        return Results.NoContent();
    }

    private static async Task<AuthTokenResponse> CreateTokenPairAsync(NpgsqlConnection connection, NpgsqlTransaction tx,
        AppUser user, IReadOnlyList<string> roles, HttpContext http, IConfiguration configuration, CancellationToken ct)
    {
        var issuer = configuration["Jwt:Issuer"] ?? "CandyShop.Api";
        var audience = configuration["Jwt:Audience"] ?? "CandyShop.Client";
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configuration["Jwt:SigningKey"]!));
        var now = DateTime.UtcNow;
        var expires = now.Add(AccessLifetime);
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, user.AuthSubject),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
            new(JwtRegisteredClaimNames.Iat, new DateTimeOffset(now).ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64),
            new("preferred_username", user.UserName), new(JwtRegisteredClaimNames.Email, user.Email),
            new("token_version", user.TokenVersion.ToString())
        };
        claims.AddRange(roles.Select(role => new Claim("role", role == "Administrator" ? "POWER-USER" : role)));
        var jwt = new JwtSecurityToken(issuer, audience, claims, now, expires,
            new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        var accessToken = new JwtSecurityTokenHandler().WriteToken(jwt);
        var refreshToken = Microsoft.AspNetCore.WebUtilities.WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(64));
        var refreshHash = HashRefreshToken(refreshToken);

        await using var insert = new NpgsqlCommand("INSERT INTO auth_refresh_token(user_id,token_hash,expires_at,created_ip) VALUES($1,$2,$3,$4)", connection, tx);
        insert.Parameters.AddWithValue(user.Id);
        insert.Parameters.AddWithValue(refreshHash);
        insert.Parameters.AddWithValue(DateTimeOffset.UtcNow.Add(RefreshLifetime));
        insert.Parameters.AddWithValue((object?)http.Connection.RemoteIpAddress?.ToString() ?? DBNull.Value);
        await insert.ExecuteNonQueryAsync(ct);

        return new AuthTokenResponse("Bearer", accessToken, refreshToken, (int)AccessLifetime.TotalSeconds,
            new AuthenticatedUser(user.Id, user.UserName, user.Email, user.DisplayName, roles));
    }

    private static async Task<List<string>> ReadRoleNamesAsync(NpgsqlConnection connection, NpgsqlTransaction tx, long userId, CancellationToken ct)
    {
        var roles = new List<string>();
        await using var cmd = new NpgsqlCommand("SELECT r.name FROM app_role r JOIN user_role ur ON ur.role_id=r.id WHERE ur.user_id=$1 ORDER BY r.name", connection, tx);
        cmd.Parameters.AddWithValue(userId);
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct)) roles.Add(reader.GetString(0));
        return roles;
    }

    private static AppUser ReadUser(NpgsqlDataReader reader) => new()
    {
        Id = reader.GetInt64(0), AuthSubject = reader.GetString(1), UserName = reader.GetString(2),
        Email = reader.GetString(3), DisplayName = reader.IsDBNull(4) ? null : reader.GetString(4),
        PasswordHash = reader.IsDBNull(5) ? null : reader.GetString(5), IsActive = reader.GetBoolean(6),
        TokenVersion = reader.GetInt32(7)
    };

    private static bool IsStrongPassword(string? password) => password is { Length: >= 12 }
        && password.Any(char.IsLower) && password.Any(char.IsUpper) && password.Any(char.IsDigit);

    private static string HashRefreshToken(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
}
