using Microsoft.AspNetCore.Authentication.Cookies;
using Serilog;
using WEB_453502_OGIENKO.UI.Extensions;
using WEB_453502_OGIENKO.UI.Services;
using WEB_453502_OGIENKO.UI.Services.FileService;

var builder=WebApplication.CreateBuilder(args);
builder.Host.UseSerilog((context,services,configuration)=>configuration.ReadFrom.Configuration(context.Configuration).ReadFrom.Services(services).Enrich.FromLogContext());
builder.Services.AddControllersWithViews();
builder.RegisterCustomServices();
builder.Services.AddRazorPages();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(options=>
{
    options.LoginPath="/Account/Login";
    options.LogoutPath="/Account/Logout";
    options.Cookie.HttpOnly=true;
    options.Cookie.SecurePolicy=CookieSecurePolicy.Always;
    options.Cookie.SameSite=SameSiteMode.Lax;
    options.SlidingExpiration=true;
});
builder.Services.AddAuthorizationBuilder().AddPolicy("admin",policy=>policy.RequireRole("POWER-USER"));
builder.Services.AddScoped<IFileService,LocalFileService>();

var app=builder.Build();
app.UseMiddleware<WEB_453502_OGIENKO.UI.Middleware.StatusCodeLoggingMiddleware>();
if(!app.Environment.IsDevelopment()){app.UseExceptionHandler("/Home/Error");app.UseHsts();}
app.UseHttpsRedirection();app.UseRouting();app.UseAuthentication();app.UseAuthorization();app.MapStaticAssets();
app.MapControllerRoute(name:"default",pattern:"{controller=Home}/{action=Index}/{id?}").WithStaticAssets();
app.MapRazorPages().RequireAuthorization("admin");
app.Run();
