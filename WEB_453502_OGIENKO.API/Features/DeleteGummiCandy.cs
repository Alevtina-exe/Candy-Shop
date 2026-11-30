using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WEB_453502_OGIENKO.API.Abstractions;
using WEB_453502_OGIENKO.API.Data;
using WEB_453502_OGIENKO.Domain.Models;

namespace WEB_453502_OGIENKO.API.Features;

public static class DeleteGummiCandy
{
    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            app.MapDelete("api/gummicandy/{id:int}", Handler)
               .WithName("DeleteGummiCandy")
               .WithTags("GummiCandy")
               .RequireAuthorization("admin");
        }
    }

    public static async Task<IResult> Handler(
        int id,
        [FromServices] AppDbContext db,
        [FromServices] IWebHostEnvironment env)
    {
        var candy = await db.Candies.FirstOrDefaultAsync(c => c.Id == id);
        if (candy == null)
        {
            return TypedResults.NotFound(ResponseData<bool>.Error("Объект не найден"));
        }

        if (!string.IsNullOrEmpty(candy.Image) && !candy.Image.Contains("noimage.jpg"))
        {
            var fileName = Path.GetFileName(candy.Image);
            var filePath = Path.Combine(env.WebRootPath, "Images", fileName);

            if (System.IO.File.Exists(filePath))
            {
                System.IO.File.Delete(filePath);
            }
        }

        db.Candies.Remove(candy);
        await db.SaveChangesAsync();

        return TypedResults.Ok(ResponseData<bool>.Success(true));
    }
}