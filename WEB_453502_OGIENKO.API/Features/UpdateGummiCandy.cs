using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Hybrid;
using WEB_453502_OGIENKO.API.Abstractions;
using Npgsql;
using WEB_453502_OGIENKO.Infrastructure.Services;
using WEB_453502_OGIENKO.Infrastructure.Use_Cases;

namespace WEB_453502_OGIENKO.API.Features;

public static class UpdateGummiCandy
{
    public sealed record RequestDTO(string Name, string Description, decimal Price, decimal WeightGrams, int CategoryId);

    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapPut("api/gummicandy/{id:int}", Handler)
               .DisableAntiforgery()
               .WithName("UpdateGummiCandy")
               .WithTags("GummiCandy")
               .RequireAuthorization("admin");
        }
    }

    public static async Task<IResult> Handler(
        int id,
        [FromForm] RequestDTO request,
        HttpContext httpContext,
        IFormFile? file,
        [FromServices] IMediator mediator,
        [FromServices] NpgsqlDataSource dataSource,
        [FromServices] CurrentAppUserAccessor userAccessor,
        [FromServices] HybridCache cache,
        CancellationToken cancellationToken)
    {
        if (request.WeightGrams <= 0 || request.Price <= 0)
            return TypedResults.BadRequest(new { error = "Цена и масса упаковки должны быть больше нуля." });
        string? newImagePath = null;

        if (file != null && file.Length > 0)
        {
            newImagePath = await mediator.Send(new SaveImage(file));
        }

        var result = await mediator.Send(new UpdateProduct(
            id, request.Name, request.Description, request.Price, request.WeightGrams, request.CategoryId, newImagePath));

        if (!result.Successfull)
            return TypedResults.NotFound(result);

        var user = await userAccessor.GetOrCreateAsync();
        await using (var connection = await dataSource.OpenConnectionAsync(cancellationToken))
            await AuditSql.InsertAsync(connection, null, httpContext, user, "PRODUCT_UPDATED", "product", id.ToString(), new { request.Name, request.Price, request.WeightGrams, request.CategoryId }, cancellationToken);
        await cache.RemoveByTagAsync("catalog", cancellationToken);

        return TypedResults.Ok(result);
    }
}
