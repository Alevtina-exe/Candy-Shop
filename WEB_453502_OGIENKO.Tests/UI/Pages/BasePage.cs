using Microsoft.Playwright;

namespace WEB_453502_OGIENKO.Tests.UI.Pages;

public class BasePage
{
    protected readonly IPage Page;
    protected readonly string BaseUrl;

    public BasePage(IPage page, string baseUrl)
    {
        Page = page;
        BaseUrl = baseUrl;
    }

    public async Task NavigateAsync(string path)
    {
        await Page.GotoAsync($"{BaseUrl}{path}");
    }

    public async Task TakeScreenshotAsync(string name)
    {
        await Page.ScreenshotAsync(new PageScreenshotOptions { Path = $"Screenshot_{name}_{DateTime.Now:yyyyMMdd_HHmmss}.png" });
    }
}