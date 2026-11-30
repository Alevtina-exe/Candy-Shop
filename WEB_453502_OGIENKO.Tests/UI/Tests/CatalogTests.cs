using Microsoft.Playwright.Xunit;
using WEB_453502_OGIENKO.Tests.UI.Pages;

namespace WEB_453502_OGIENKO.Tests.UI.Tests;

public class CatalogTests : PageTest
{
    private const string BaseUrl = "https://localhost:7001";
    private CatalogPage _catalogPage = null!;

    public override async Task InitializeAsync()
    {
        await base.InitializeAsync();
        _catalogPage = new CatalogPage(Page, BaseUrl);
    }

    [Fact]
    public async Task Catalog_ShouldLoad_WithItemsAndPagination()
    {
        try
        {
            await _catalogPage.GoToAsync();

            await Page.WaitForSelectorAsync(".card");

            var count = await _catalogPage.GetCandyCountAsync();
            Assert.True(count > 0, "Товары не загрузились!");

            var isPagVisible = await _catalogPage.IsPaginationVisibleAsync();
            Assert.True(isPagVisible, "Пагинация не отображается!");

            await _catalogPage.TakeScreenshotAsync("Catalog_Success");
        }
        catch (Exception)
        {
            await _catalogPage.TakeScreenshotAsync("Catalog_Failed");
            throw;
        }
    }

    [Fact]
    public async Task Catalog_ShouldAddItemToCart_WhenClicked()
    {
        try
        {
            await _catalogPage.GoToAsync();
            await Page.WaitForSelectorAsync(".card");

            await _catalogPage.ClickFirstAddToCartAsync();

            await Page.WaitForURLAsync(url =>
                url.Contains("localhost:8080") ||
                url.Contains("/realms/") ||
                url.Contains("Cart") ||
                !url.Contains("/Catalog"),
                new() { Timeout = 10000 });

            await _catalogPage.TakeScreenshotAsync("AddToCart_Redirect");
        }
        catch (Exception)
        {
            await _catalogPage.TakeScreenshotAsync("AddToCart_Failed");
            throw;
        }
    }
}