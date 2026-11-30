using MediatR;
using WEB_453502_OGIENKO.API.Data;
using WEB_453502_OGIENKO.Domain.Entities;
using WEB_453502_OGIENKO.Domain.Models;

namespace WEB_453502_OGIENKO.API.Use_Cases
{
    public sealed record AddProduct(
        string Name,
        string Description,
        double Price,
        int CategoryId,
        string? ImagePath) : IRequest<ResponseData<GummiCandy>>;

    public class AddGummiCandyHandler(AppDbContext db) : IRequestHandler<AddProduct, ResponseData<GummiCandy>>
    {
        public async Task<ResponseData<GummiCandy>> Handle(AddProduct request, CancellationToken cancellationToken)
        {
            var newCandy = new GummiCandy
            {
                Name = request.Name,
                Description = request.Description,
                Price = request.Price,
                CategoryId = request.CategoryId,
                Image = request.ImagePath ?? "Images/noimage.jpg"
            };

            db.Candies.Add(newCandy);
            await db.SaveChangesAsync(cancellationToken);

            return ResponseData<GummiCandy>.Success(newCandy);
        }
    }
}