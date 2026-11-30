using Microsoft.Playwright;
using Microsoft.Playwright.Xunit;
using WEB_453502_OGIENKO.Tests.UI.Pages;

namespace WEB_453502_OGIENKO.Tests.UI.Tests;

public class CartAndAdminTests : PageTest
{
    private const string BaseUrl = "https://localhost:7001";
    private CartPage _cartPage = null!;
    private AdminPage _adminPage = null!;

    public override async Task InitializeAsync()
    {
        await base.InitializeAsync();
        _cartPage = new CartPage(Page, BaseUrl);
        _adminPage = new AdminPage(Page, BaseUrl);
    }

    [Fact]
    public async Task Cart_ShouldBeEmpty_ForGuestUser()
    {
        try
        {
            await _cartPage.GoToAsync();
            await Page.WaitForSelectorAsync("body");
            var isEmpty = await _cartPage.IsCartEmptyAsync();
            Assert.True(isEmpty, "Для гостя корзина должна быть пуста");
            await _cartPage.TakeScreenshotAsync("Cart_Empty");
        }
        catch (Exception)
        {
            await _cartPage.TakeScreenshotAsync("Cart_Empty_Failed");
            throw;
        }
    }

    [Fact]
    public async Task Admin_ShouldRedirectToLogin_WhenNotAuthenticated()
    {
        try
        {
            await _adminPage.GoToAsync();

            await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

            var currentUrl = Page.Url;

            var isBlocked = currentUrl.Contains("keycloak") ||
                            currentUrl.Contains("realms") ||
                            currentUrl.Contains("Login") ||
                            !currentUrl.Contains("/Admin/GummiCandyPages");

            Assert.True(isBlocked, $"Доступ в админку не защищен! Текущий URL: {currentUrl}");

            var createBtn = Page.Locator("a:has-text('Создать')");
            Assert.False(await createBtn.IsVisibleAsync(), "Кнопка создания товара видна неавторизованному пользователю!");

            await _adminPage.TakeScreenshotAsync("Admin_Redirect_Blocked");
        }
        catch (Exception)
        {
            await _adminPage.TakeScreenshotAsync("Admin_Redirect_Failed");
            throw;
        }
    }
}