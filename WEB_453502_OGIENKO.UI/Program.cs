using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Serilog;
using WEB_453502_OGIENKO.UI.Extensions;
using WEB_453502_OGIENKO.UI.HelperClasses;
using WEB_453502_OGIENKO.UI.Services;
using WEB_453502_OGIENKO.UI.Services.FileService;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("TempDbContext") ?? throw new InvalidOperationException("Connection string 'TempDbContext' not found.");
var keycloakData = builder.Configuration.GetSection("Keycloak").Get<KeycloakData>();

builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services)
    .Enrich.FromLogContext());

builder.Services.AddControllersWithViews();
builder.RegisterCustomServices();
builder.Services.AddRazorPages();

builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = "keycloak";
    })
    .AddCookie()
    .AddOpenIdConnect("keycloak", options =>
    {
        options.Authority = $"{keycloakData.Host}/realms/{keycloakData.Realm}";
        options.ClientId = keycloakData.ClientId;
        options.ClientSecret = keycloakData.ClientSecret;
        options.ResponseType = OpenIdConnectResponseType.Code;
        options.Scope.Add("openid");
        options.SaveTokens = true;
        options.RequireHttpsMetadata = false;
        options.MetadataAddress = $"{keycloakData.Host}/realms/{keycloakData.Realm}/.well-known/openid-configuration";
    });
builder.Services.AddAuthorizationBuilder()
    .AddPolicy("admin", p => p.RequireRole("POWER-USER"));

builder.Services.AddScoped<IFileService, LocalFileService>();

builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession();
builder.Services.AddScoped<Cart>(sp =>
{
    var contextAccessor = sp.GetRequiredService<IHttpContextAccessor>();
    var session = contextAccessor.HttpContext!.Session;
    return new SessionCart(session);
});

var app = builder.Build();

app.UseMiddleware<WEB_453502_OGIENKO.UI.Middleware.StatusCodeLoggingMiddleware>();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.UseSession();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
    .RequireAuthorization("admin");

app.Run();
