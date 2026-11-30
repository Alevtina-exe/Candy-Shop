namespace WEB_453502_OGIENKO.UI.Middleware
{
    public class StatusCodeLoggingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<StatusCodeLoggingMiddleware> _logger;

        public StatusCodeLoggingMiddleware(RequestDelegate next, ILogger<StatusCodeLoggingMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            await _next(context);

            var statusCode = context.Response.StatusCode;

            if (statusCode < 200 || statusCode >= 300)
            {
                var path = context.Request.Path;

                _logger.LogInformation("---> request {Path} returns {StatusCode}", path, statusCode);
            }
        }
    }
}