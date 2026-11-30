using Microsoft.AspNetCore.Http;

namespace WEB_453502_OGIENKO.UI.Extensions;

public static class HttpRequestExtensions
{
    private const string XRequestedWithHeader = "X-Requested-With";
    private const string XmlHttpRequest = "XMLHttpRequest";

    public static bool IsAjaxRequest(this HttpRequest request)
    {
        if (request == null)
            throw new ArgumentNullException(nameof(request));

        if (request.Headers.TryGetValue(XRequestedWithHeader, out var value))
        {
            return string.Equals(value.ToString(), XmlHttpRequest, StringComparison.OrdinalIgnoreCase);
        }

        return false;
    }
}