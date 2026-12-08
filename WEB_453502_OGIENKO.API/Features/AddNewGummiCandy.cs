using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Hybrid;
using WEB_453502_OGIENKO.API.Abstractions;
using Npgsql;
using WEB_453502_OGIENKO.Infrastructure.Services;
using WEB_453502_OGIENKO.Infrastructure.Use_Cases;
using WEB_453502_OGIENKO.Domain.Entities;
using WEB_453502_OGIENKO.Domain.Models;

namespace WEB_453502_OGIENKO.API.Features;

public static class AddNewGummiCandy
{
    public sealed record RequestDTO(string Name, string Description, decimal Price, decimal WeightGrams, int CategoryId);

    public class RequestValidator : AbstractValidator<RequestDTO>
    {
        public RequestValidator()
        {
            RuleFor(r => r.Name).NotEmpty().MaximumLength(100);
            RuleFor(r => r.Description).NotEmpty();
            RuleFor(r => r.Price).GreaterThan(0);
            RuleFor(r => r.WeightGrams).GreaterThan(0);
            RuleFor(r => r.CategoryId).GreaterThan(0);
        }
    }

    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapPost("api/gummicandy", Handler)
               .DisableAntiforgery()
               .WithName("CreateGummiCandy")
               .WithTags("GummiCandy")
               .RequireAuthorization("admin");
        }
    }

    public static async Task<IResult> Handler(
        [FromForm] RequestDTO request,
        HttpContext httpContext,
        IFormFile? file,
        [FromServices] IMediator mediator,
        [FromServices] NpgsqlDataSource dataSource,
        [FromServices] CurrentAppUserAccessor userAccessor,
        [FromServices] IValidator<RequestDTO> validator,
        [FromServices] HybridCache cache,
        CancellationToken cancellationToken)
    {
        var validationResult = await validator.ValidateAsync(request);
        if (!validationResult.IsValid)
        {
            return TypedResults.BadRequest(ResponseData<GummiCandy>.Error("Ошибка валидации"));
        }

        string? imagePath = null;
        if (file != null && file.Length > 0)
        {
            imagePath = await mediator.Send(new SaveImage(file));
        }

        var result = await mediator.Send(new AddProduct(
            request.Name, request.Description, request.Price, request.WeightGrams, request.CategoryId, imagePath), cancellationToken);

        if (!result.Successfull)
            return TypedResults.BadRequest(result);

        var user = await userAccessor.GetOrCreateAsync();
        await using (var connection = await dataSource.OpenConnectionAsync(cancellationToken))
            await AuditSql.InsertAsync(connection, null, httpContext, user, "PRODUCT_CREATED", "product", result.Data!.Id.ToString(), new { request.Name, request.Price, request.WeightGrams, request.CategoryId }, cancellationToken);
        await cache.RemoveByTagAsync("catalog", cancellationToken);

        return TypedResults.Created($"/api/gummicandy/{result.Data!.Id}", result);
    }
}
