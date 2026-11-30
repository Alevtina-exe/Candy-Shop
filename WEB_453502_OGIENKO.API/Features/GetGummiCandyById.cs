using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WEB_453502_OGIENKO.API.Abstractions;
using WEB_453502_OGIENKO.API.Data;
using WEB_453502_OGIENKO.Domain.Entities;
using WEB_453502_OGIENKO.Domain.Models;

namespace WEB_453502_OGIENKO.API.Features;

public static class GetGummiCandyById
{
    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapGet("api/gummicandy/{id:int}", Handler)
               .WithName("GetGummiCandyById")
               .WithTags("GummiCandy")
               .AllowAnonymous();
        }
    }

    public static async Task<IResult> Handler(int id, [FromServices] AppDbContext db)
    {
        var candy = await db.Candies
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id);

        if (candy is null)
        {
            return TypedResults.NotFound(ResponseData<GummiCandy>.Error("Объект не найден"));
        }

        return TypedResults.Ok(ResponseData<GummiCandy>.Success(candy));
    }
}