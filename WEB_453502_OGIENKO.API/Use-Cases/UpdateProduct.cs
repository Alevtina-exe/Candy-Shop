using MediatR;
using Microsoft.EntityFrameworkCore;
using WEB_453502_OGIENKO.API.Data;
using WEB_453502_OGIENKO.Domain.Entities;
using WEB_453502_OGIENKO.Domain.Models;

namespace WEB_453502_OGIENKO.API.Use_Cases
{
    public sealed record UpdateProduct(
        int Id,
        string Name,
        string Description,
        double Price,
        int CategoryId,
        string? NewImagePath) : IRequest<ResponseData<GummiCandy>>;

    public class UpdateGummiCandyHandler(AppDbContext db) : IRequestHandler<UpdateProduct, ResponseData<GummiCandy>>
    {
        public async Task<ResponseData<GummiCandy>> Handle(UpdateProduct request, CancellationToken cancellationToken)
        {
            var candy = await db.Candies.FirstOrDefaultAsync(c => c.Id == request.Id, cancellationToken);
            if (candy is null)
            {
                return ResponseData<GummiCandy>.Error("Объект не найден");
            }

            if (!string.IsNullOrEmpty(request.NewImagePath))
            {
                candy.Image = request.NewImagePath;
            }

            candy.Name = request.Name;
            candy.Description = request.Description;
            candy.Price = request.Price;
            candy.CategoryId = request.CategoryId;

            await db.SaveChangesAsync(cancellationToken);

            return ResponseData<GummiCandy>.Success(candy);
        }
    }
}