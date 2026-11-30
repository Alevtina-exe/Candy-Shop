using Microsoft.Playwright;

namespace WEB_453502_OGIENKO.Tests.UI.Pages;

public class CartPage : BasePage
{
    public CartPage(IPage page, string baseUrl) : base(page, baseUrl) { }

    private ILocator EmptyCartMessage => Page.Locator(".alert-info");
    private ILocator TotalPrice => Page.Locator(".text-success");
    private ILocator CartItems => Page.Locator("table tbody tr");

    public async Task GoToAsync() => await NavigateAsync("/Cart");

    public async Task<bool> IsCartEmptyAsync() => await EmptyCartMessage.IsVisibleAsync();

    public async Task<int> GetCartItemsCountAsync() => await CartItems.CountAsync();
}