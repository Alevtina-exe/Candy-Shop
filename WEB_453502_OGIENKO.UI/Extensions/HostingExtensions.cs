using WEB_453502_OGIENKO.UI.HelperClasses;
using WEB_453502_OGIENKO.UI.Models;
using WEB_453502_OGIENKO.UI.Services.Authentication;

namespace WEB_453502_OGIENKO.UI.Extensions
{
    public static class HostingExtensions
    {
        public static void RegisterCustomServices(this WebApplicationBuilder builder)
        {
            builder.Services.AddHttpContextAccessor();
            var uriData = builder.Configuration.GetSection("UriData").Get<UriData>() ?? new UriData();
            builder.Services.AddHttpClient<IGummiCandyService, ApiGummiCandyService>(opt =>
                opt.BaseAddress = new Uri(uriData.ApiUri + "gummicandy/"));
            builder.Services.AddHttpClient<IGummiCategoryService, ApiGummiCategoryService>(opt =>
                opt.BaseAddress = new Uri(uriData.ApiUri + "categories/"));
            builder.Services.Configure<KeycloakData>(builder.Configuration.GetSection("Keycloak"));
            builder.Services.AddHttpClient<ITokenAccessor, KeycloakTokenAccessor>();
        }
    }
}
