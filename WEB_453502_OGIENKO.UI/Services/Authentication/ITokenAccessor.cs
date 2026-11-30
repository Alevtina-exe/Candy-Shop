namespace WEB_453502_OGIENKO.UI.Services.Authentication
{
    public interface ITokenAccessor
    {
        Task SetAuthorizationHeaderAsync(HttpClient httpClient, bool isClient);
    }
}
