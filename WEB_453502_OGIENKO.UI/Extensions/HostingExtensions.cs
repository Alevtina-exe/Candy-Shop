using WEB_453502_OGIENKO.UI.Models;
using WEB_453502_OGIENKO.UI.Services.Authentication;

namespace WEB_453502_OGIENKO.UI.Extensions;

public static class HostingExtensions
{
    public static void RegisterCustomServices(this WebApplicationBuilder builder)
    {
        builder.Services.AddHttpContextAccessor();
        var uriData=builder.Configuration.GetSection("UriData").Get<UriData>()??new UriData();
        var apiRoot=new Uri(uriData.ApiUri.TrimEnd('/')+"/");
        builder.Services.AddHttpClient("api",client=>client.BaseAddress=apiRoot);
        builder.Services.AddHttpClient<IGummiCandyService,ApiGummiCandyService>(client=>client.BaseAddress=new Uri(apiRoot,"gummicandy/"));
        builder.Services.AddHttpClient<IGummiCategoryService,ApiGummiCategoryService>(client=>client.BaseAddress=new Uri(apiRoot,"categories/"));
        builder.Services.AddHttpClient<ICartService,ApiCartService>(client=>client.BaseAddress=new Uri(apiRoot,"cart/"));
        builder.Services.AddHttpClient<IAuditLogService,ApiAuditLogService>(client=>client.BaseAddress=new Uri(apiRoot,"admin/audit"));
        builder.Services.AddHttpClient<ITokenAccessor,LocalJwtTokenAccessor>(client=>client.BaseAddress=apiRoot);
        builder.Services.AddHttpClient<IUserAdminService,ApiUserAdminService>(client=>client.BaseAddress=apiRoot);
    }
}
