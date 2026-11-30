using Microsoft.Playwright;

namespace WEB_453502_OGIENKO.Tests.UI.Pages;

public class AdminPage : BasePage
{
    public AdminPage(IPage page, string baseUrl) : base(page, baseUrl) { }

    public async Task GoToAsync() => await NavigateAsync("/Admin/GummiCandyPages/Index");

    public async Task<bool> WaitForRedirectToLoginAsync()
    {
        try
        {
            await Page.WaitForURLAsync(url => url.Contains("keycloak") || url.Contains("Account/Login"), new() { Timeout = 10000 });
            return true;
        }
        catch (TimeoutException)
        {
            return false;
        }
    }
}