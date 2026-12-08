using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Threading.RateLimiting;
using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;
using Npgsql;
using WEB_453502_OGIENKO.API.Extensions;
using WEB_453502_OGIENKO.Infrastructure;
using WEB_453502_OGIENKO.Infrastructure.Data;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddHttpContextAccessor();
builder.Services.AddControllers();
builder.Services.AddValidatorsFromAssembly(typeof(Program).Assembly);

var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? "CandyShop.Api";
var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "CandyShop.Client";
var jwtSigningKey = builder.Configuration["Jwt:SigningKey"];
if (string.IsNullOrWhiteSpace(jwtSigningKey) || Encoding.UTF8.GetByteCount(jwtSigningKey) < 32)
    throw new InvalidOperationException("Configure Jwt:SigningKey as a secret of at least 32 UTF-8 bytes.");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
{
    options.MapInboundClaims = false;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true, ValidIssuer = jwtIssuer,
        ValidateAudience = true, ValidAudience = jwtAudience,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSigningKey)),
        ValidateLifetime = true, ClockSkew = TimeSpan.FromSeconds(30),
        NameClaimType = "preferred_username", RoleClaimType = "role"
    };
    options.Events = new JwtBearerEvents
    {
        OnTokenValidated = async context =>
        {
            var principal = context.Principal;
            var subject = principal?.FindFirstValue(JwtRegisteredClaimNames.Sub)
                ?? principal?.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(subject) || !int.TryParse(principal?.FindFirst("token_version")?.Value, out var version))
            {
                context.Fail("Invalid token claims.");
                return;
            }
            var data = context.HttpContext.RequestServices.GetRequiredService<NpgsqlDataSource>();
            await using var command = data.CreateCommand("SELECT token_version FROM app_user WHERE auth_subject=$1 AND is_active=TRUE");
            command.Parameters.AddWithValue(subject);
            var currentVersion = await command.ExecuteScalarAsync(context.HttpContext.RequestAborted);
            if (currentVersion is null || Convert.ToInt32(currentVersion) != version)
                context.Fail("Token was revoked or the account is inactive.");
        }
    };
});

builder.Services.AddAuthorizationBuilder().AddPolicy("admin", policy => policy.RequireRole("POWER-USER"));
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("auth", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit=10,Window=TimeSpan.FromMinutes(1),QueueLimit=0,AutoReplenishment=true }));
});
builder.Services.AddHybridCache();
builder.Services.AddDistributedMemoryCache();

var app = builder.Build();
await DbInitializer.SeedData(app);
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapIEndpoints();
app.Run();
