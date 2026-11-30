using Microsoft.Playwright;

namespace WEB_453502_OGIENKO.Tests.UI.Pages;

public class CatalogPage : BasePage
{
    public CatalogPage(IPage page, string baseUrl) : base(page, baseUrl) { }

    private ILocator CandyCards => Page.Locator(".card");
    private ILocator AddToCartButtons => Page.Locator("button:has-text('Добавить в корзину')");
    private ILocator Pagination => Page.Locator(".pagination");

    public async Task GoToAsync() => await NavigateAsync("/Catalog");

    public async Task<int> GetCandyCountAsync() => await CandyCards.CountAsync();

    public async Task ClickFirstAddToCartAsync()
    {
        await AddToCartButtons.First.WaitForAsync(new() { State = WaitForSelectorState.Visible });
        await AddToCartButtons.First.ClickAsync();
    }

    public async Task<bool> IsPaginationVisibleAsync() => await Pagination.IsVisibleAsync();
}