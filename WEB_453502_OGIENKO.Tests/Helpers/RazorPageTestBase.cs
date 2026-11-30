using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace WEB_453502_OGIENKO.Tests.Helpers;

public static class RazorPageTestBase
{
    public static PageContext CreatePageContext()
    {
        var http = new DefaultHttpContext();
        return new PageContext
        {
            HttpContext = http,
            ViewData = new ViewDataDictionary(
                new EmptyModelMetadataProvider(),
                new ModelStateDictionary())
        };
    }
}