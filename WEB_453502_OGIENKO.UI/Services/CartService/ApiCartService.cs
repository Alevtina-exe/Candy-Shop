using System.Net.Http.Json;
using WEB_453502_OGIENKO.UI.Services.Authentication;

namespace WEB_453502_OGIENKO.UI.Services.CartService;

public sealed class ApiCartService(
    HttpClient httpClient,
    ITokenAccessor tokenAccessor,
    IHttpContextAccessor contextAccessor,
    ILogger<ApiCartService> logger) : ICartService
{
    private async Task<bool> AuthorizeAsync()
    {
        if (contextAccessor.HttpContext?.User.Identity?.IsAuthenticated != true)
            return false;

        try
        {
            await tokenAccessor.SetAuthorizationHeaderAsync(httpClient);
            return true;
        }
        catch (Exception ex)
        {
            logger.LogWarning("Не удалось получить токен пользователя для корзины: {Message}", ex.Message);
            return false;
        }
    }

    public async Task<CartSummary> GetMineAsync()
    {
        if (!await AuthorizeAsync())
            return new CartSummary();

        try
        {
            return await httpClient.GetFromJsonAsync<CartSummary>("me") ?? new CartSummary();
        }
        catch (Exception ex)
        {
            logger.LogError("Не удалось загрузить корзину: {Message}", ex.Message);
            return new CartSummary();
        }
    }

    public Task<bool> AddAsync(int productId, int quantity = 1) =>
        SendAsync(() => httpClient.PostAsJsonAsync($"items/{productId}", new { quantity }));

    public Task<bool> SetQuantityAsync(int productId, int quantity) =>
        SendAsync(() => httpClient.PutAsJsonAsync($"items/{productId}", new { quantity }));

    public Task<bool> RemoveAsync(int productId) =>
        SendAsync(() => httpClient.DeleteAsync($"items/{productId}"));

    public Task<bool> ClearAsync() => SendAsync(() => httpClient.DeleteAsync("items"));

    public async Task<long?> CheckoutAsync(string deliveryAddress, string contactPhone)
    {
        if (!await AuthorizeAsync())
            return null;

        try
        {
            using var response = await httpClient.PostAsJsonAsync("../orders", new { deliveryAddress, contactPhone });
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Не удалось оформить заказ: HTTP {StatusCode}", response.StatusCode);
                return null;
            }

            var order = await response.Content.ReadFromJsonAsync<OrderSummary>();
            return order?.Id;
        }
        catch (Exception ex)
        {
            logger.LogError("Ошибка оформления заказа: {Message}", ex.Message);
            return null;
        }
    }

    public async Task<List<OrderSummary>> GetOrdersAsync()
    {
        if (!await AuthorizeAsync())
            return [];

        try
        {
            return await httpClient.GetFromJsonAsync<List<OrderSummary>>("../orders/me") ?? [];
        }
        catch (Exception ex)
        {
            logger.LogError("Не удалось загрузить заказы: {Message}", ex.Message);
            return [];
        }
    }

    public async Task<OrderSummary?> GetOrderAsync(long orderId)
    {
        if (!await AuthorizeAsync())
            return null;

        try
        {
            using var response = await httpClient.GetAsync($"../orders/{orderId}");
            return response.IsSuccessStatusCode
                ? await response.Content.ReadFromJsonAsync<OrderSummary>()
                : null;
        }
        catch (Exception ex)
        {
            logger.LogError("Не удалось загрузить заказ {OrderId}: {Message}", orderId, ex.Message);
            return null;
        }
    }

    public async Task<List<OrderSummary>> GetAllOrdersAsync()
    {
        if (!await AuthorizeAsync())
            return [];

        try
        {
            return await httpClient.GetFromJsonAsync<List<OrderSummary>>("../admin/orders?pageNo=1&pageSize=100") ?? [];
        }
        catch (Exception ex)
        {
            logger.LogError("Не удалось загрузить список заказов: {Message}", ex.Message);
            return [];
        }
    }

    public Task<bool> ChangeOrderStatusAsync(long orderId, string status, string? comment) =>
        SendAsync(() => httpClient.PutAsJsonAsync($"../admin/orders/{orderId}/status", new { status, comment }));

    private async Task<bool> SendAsync(Func<Task<HttpResponseMessage>> send)
    {
        if (!await AuthorizeAsync())
            return false;

        try
        {
            using var response = await send();
            if (response.IsSuccessStatusCode)
                return true;

            logger.LogWarning("Операция с корзиной завершилась с HTTP {StatusCode}", response.StatusCode);
            return false;
        }
        catch (Exception ex)
        {
            logger.LogError("Ошибка операции с корзиной: {Message}", ex.Message);
            return false;
        }
    }
}
