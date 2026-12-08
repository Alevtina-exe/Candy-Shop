using System.Net.Http.Json;
using WEB_453502_OGIENKO.UI.Services.Authentication;

namespace WEB_453502_OGIENKO.UI.Services.AuditLogService;

public sealed class ApiAuditLogService(
    HttpClient httpClient,
    ITokenAccessor tokenAccessor,
    IHttpContextAccessor contextAccessor,
    ILogger<ApiAuditLogService> logger) : IAuditLogService
{
    public async Task<List<AuditLogSummary>> GetRecentAsync(int pageNo = 1, int pageSize = 50)
    {
        if (contextAccessor.HttpContext?.User.Identity?.IsAuthenticated != true)
            return [];

        try
        {
            await tokenAccessor.SetAuthorizationHeaderAsync(httpClient);
            var response = await httpClient.GetAsync($"?pageNo={pageNo}&pageSize={pageSize}");
            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();
                logger.LogWarning("Не удалось загрузить журнал аудита: API вернул {StatusCode}. Ответ: {Response}",
                    response.StatusCode, error);
                return [];
            }
            return await response.Content.ReadFromJsonAsync<List<AuditLogSummary>>() ?? [];
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Не удалось загрузить журнал действий.");
            return [];
        }
    }
}
