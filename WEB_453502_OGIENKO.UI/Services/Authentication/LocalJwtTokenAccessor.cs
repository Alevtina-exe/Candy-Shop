using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace WEB_453502_OGIENKO.UI.Services.Authentication;

public sealed class LocalJwtTokenAccessor(IHttpContextAccessor contextAccessor, HttpClient apiClient) : ITokenAccessor
{
    public async Task SetAuthorizationHeaderAsync(HttpClient targetClient)
    {
        var context = contextAccessor.HttpContext
            ?? throw new AuthenticationFailureException("HTTP-контекст пользователя отсутствует.");
        var session = await context.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        if (session.Principal is null)
            throw new AuthenticationFailureException("Пользователь не вошёл в систему.");

        var accessToken = await context.GetTokenAsync("access_token");
        var expiresAtValue = await context.GetTokenAsync("expires_at");
        if (string.IsNullOrWhiteSpace(accessToken) || !DateTimeOffset.TryParse(expiresAtValue, out var expiresAt)
            || expiresAt <= DateTimeOffset.UtcNow.AddSeconds(45))
        {
            var refreshToken = await context.GetTokenAsync("refresh_token");
            if (string.IsNullOrWhiteSpace(refreshToken))
                throw new AuthenticationFailureException("Срок действия сессии истёк. Войдите снова.");

            using var response = await apiClient.PostAsJsonAsync("auth/refresh", new { refreshToken }, context.RequestAborted);
            if (!response.IsSuccessStatusCode)
            {
                await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                throw new AuthenticationFailureException("Не удалось обновить токен. Войдите снова.");
            }
            var tokens = await response.Content.ReadFromJsonAsync<TokenResponse>(context.RequestAborted)
                ?? throw new AuthenticationFailureException("API вернул пустой ответ при обновлении токена.");
            accessToken = tokens.AccessToken;
            expiresAt = DateTimeOffset.UtcNow.AddSeconds(tokens.ExpiresIn);
            var properties = session.Properties ?? new AuthenticationProperties();
            properties.StoreTokens(
            [
                new AuthenticationToken { Name="access_token", Value=tokens.AccessToken },
                new AuthenticationToken { Name="refresh_token", Value=tokens.RefreshToken },
                new AuthenticationToken { Name="expires_at", Value=expiresAt.ToString("o") }
            ]);
            await context.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, session.Principal, properties);
        }

        targetClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
    }

    private sealed record TokenResponse(string AccessToken, string RefreshToken, int ExpiresIn);
}
