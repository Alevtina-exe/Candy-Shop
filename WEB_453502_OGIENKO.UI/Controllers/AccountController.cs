using System.Security.Claims;
using System.Text.Json;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using WEB_453502_OGIENKO.UI.Models;
using WEB_453502_OGIENKO.UI.Services.Authentication;

namespace WEB_453502_OGIENKO.UI.Controllers;

public class AccountController(IHttpClientFactory clients, ITokenAccessor tokenAccessor) : Controller
{
    [HttpGet]
    public IActionResult Register() => View(new RegisterUserViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterUserViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        using var response = await clients.CreateClient("api").PostAsJsonAsync("auth/register", new
        {
            userName = model.UserName.Trim(), email = model.Email.Trim(), password = model.Password,
            displayName = string.IsNullOrWhiteSpace(model.DisplayName) ? model.UserName.Trim() : model.DisplayName.Trim()
        });
        if (!response.IsSuccessStatusCode)
        {
            ModelState.AddModelError(string.Empty, await ReadErrorAsync(response));
            return View(model);
        }
        var tokens = await response.Content.ReadFromJsonAsync<AuthResponse>();
        if (tokens is null) { ModelState.AddModelError(string.Empty, "Не удалось прочитать ответ сервера."); return View(model); }
        await SignInAsync(tokens, persistent: true);
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null) => View(new LoginViewModel { ReturnUrl = returnUrl });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        using var response = await clients.CreateClient("api").PostAsJsonAsync("auth/login", new
        {
            userNameOrEmail = model.UserNameOrEmail.Trim(), password = model.Password
        });
        if (!response.IsSuccessStatusCode)
        {
            ModelState.AddModelError(string.Empty, await ReadErrorAsync(response));
            return View(model);
        }
        var tokens = await response.Content.ReadFromJsonAsync<AuthResponse>();
        if (tokens is null) { ModelState.AddModelError(string.Empty, "Не удалось прочитать ответ сервера."); return View(model); }
        await SignInAsync(tokens, model.RememberMe);
        return Url.IsLocalUrl(model.ReturnUrl) ? Redirect(model.ReturnUrl!) : RedirectToAction("Index", "Home");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        try
        {
            var client = clients.CreateClient("api");
            await tokenAccessor.SetAuthorizationHeaderAsync(client);
            using var response = await client.PostAsync("auth/logout", content: null);
        }
        catch (Exception ex) when (ex is AuthenticationFailureException or HttpRequestException or InvalidOperationException) { }
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    private async Task SignInAsync(AuthResponse tokens, bool persistent)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, tokens.User.Id.ToString()),
            new(ClaimTypes.Name, tokens.User.UserName),
            new("preferred_username", tokens.User.UserName),
            new(ClaimTypes.Email, tokens.User.Email)
        };
        foreach (var role in tokens.User.Roles)
            claims.Add(new Claim(ClaimTypes.Role, role == "Administrator" ? "POWER-USER" : role));
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var expiresAt = DateTimeOffset.UtcNow.AddSeconds(tokens.ExpiresIn);
        var properties = new AuthenticationProperties { IsPersistent = persistent, AllowRefresh = true, ExpiresUtc = DateTimeOffset.UtcNow.AddDays(30) };
        properties.StoreTokens(
        [
            new AuthenticationToken { Name="access_token", Value=tokens.AccessToken },
            new AuthenticationToken { Name="refresh_token", Value=tokens.RefreshToken },
            new AuthenticationToken { Name="expires_at", Value=expiresAt.ToString("o") }
        ]);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,new ClaimsPrincipal(identity),properties);
    }

    private static async Task<string> ReadErrorAsync(HttpResponseMessage response)
    {
        var text = await response.Content.ReadAsStringAsync();
        try { return JsonDocument.Parse(text).RootElement.GetProperty("error").GetString() ?? "Ошибка запроса."; }
        catch { return response.StatusCode == System.Net.HttpStatusCode.Unauthorized ? "Неверный логин или пароль." : "Не удалось выполнить запрос."; }
    }

    private sealed record AuthResponse(string AccessToken, string RefreshToken, int ExpiresIn, AuthUser User);
    private sealed record AuthUser(long Id, string UserName, string Email, IReadOnlyList<string> Roles);
}
