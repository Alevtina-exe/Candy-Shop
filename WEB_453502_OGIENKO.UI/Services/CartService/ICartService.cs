namespace WEB_453502_OGIENKO.UI.Services.CartService;

public interface ICartService
{
    Task<CartSummary> GetMineAsync();
    Task<bool> AddAsync(int productId, int quantity = 1);
    Task<bool> SetQuantityAsync(int productId, int quantity);
    Task<bool> RemoveAsync(int productId);
    Task<bool> ClearAsync();
    Task<long?> CheckoutAsync(string deliveryAddress, string contactPhone);
    Task<List<OrderSummary>> GetOrdersAsync();
    Task<OrderSummary?> GetOrderAsync(long orderId);
    Task<List<OrderSummary>> GetAllOrdersAsync();
    Task<bool> ChangeOrderStatusAsync(long orderId, string status, string? comment);
}
