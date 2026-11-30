using MediatR;
using Microsoft.AspNetCore.Mvc;
using WEB_453502_OGIENKO.API.Abstractions;
using WEB_453502_OGIENKO.API.Use_Cases;

namespace WEB_453502_OGIENKO.API.Features;

public static class UpdateGummiCandy
{
    public sealed record RequestDTO(string Name, string Description, double Price, int CategoryId);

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
        IFormFile? file,
        [FromServices] IMediator mediator)
    {
        string? newImagePath = null;

        if (file != null && file.Length > 0)
        {
            newImagePath = await mediator.Send(new SaveImage(file));
        }

        var result = await mediator.Send(new UpdateProduct(
            id, request.Name, request.Description, request.Price, request.CategoryId, newImagePath));

        if (!result.Successfull)
            return TypedResults.NotFound(result);

        return TypedResults.Ok(result);
    }
}