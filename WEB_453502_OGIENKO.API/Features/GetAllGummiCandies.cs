using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Hybrid;
using WEB_453502_OGIENKO.API.Abstractions;
using WEB_453502_OGIENKO.Infrastructure.Use_Cases;

namespace WEB_453502_OGIENKO.API.Features
{
    public static class GetAllGummiCandies
    {
        public sealed class Endpoint : IEndpoint
        {
            public void MapEndpoint(IEndpointRouteBuilder app)
            {
                app.MapGet("api/gummicandy/{category:regex(^[a-zA-Z\\-]+$)?}", Handler)
                   .WithName("GetGummiCandies")
                   .WithTags("GummiCandy")
                   .AllowAnonymous();
            }
        }

        public static async Task<IResult> Handler(
            string? category,
            [FromServices] IMediator mediator,
            [FromServices] HybridCache cache,
            int pageNo = 1,
            int pageSize = 12)
        {
            var cacheKey = $"gummicandy_{category}_{pageNo}_{pageSize}";

            var data = await cache.GetOrCreateAsync(
                cacheKey,
                async token => await mediator.Send(new GetListOfProducts(category, pageNo, pageSize), token),
                tags: ["catalog"],
                options: new HybridCacheEntryOptions
                {
                    Expiration = TimeSpan.FromMinutes(1),
                    LocalCacheExpiration = TimeSpan.FromSeconds(30)
                }
            );

            return TypedResults.Ok(data);
        }
    }
}
