using MediatR;
using Npgsql;
using WEB_453502_OGIENKO.Domain.Entities;
using WEB_453502_OGIENKO.Domain.Models;

namespace WEB_453502_OGIENKO.Infrastructure.Use_Cases;

public sealed record AddProduct(string Name, string Description, decimal Price, decimal WeightGrams, int CategoryId, string? ImagePath) : IRequest<ResponseData<GummiCandy>>;

public sealed class AddGummiCandyHandler(NpgsqlDataSource dataSource) : IRequestHandler<AddProduct, ResponseData<GummiCandy>>
{
    public async Task<ResponseData<GummiCandy>> Handle(AddProduct r, CancellationToken ct)
    {
        const string sql = "INSERT INTO product(name,description,price,weight_grams,image_url,category_id,is_active) VALUES($1,$2,$3,$4,$5,$6,TRUE) RETURNING id";
        await using var cmd = dataSource.CreateCommand(sql);
        cmd.Parameters.AddWithValue(r.Name); cmd.Parameters.AddWithValue(r.Description); cmd.Parameters.AddWithValue(r.Price);
        cmd.Parameters.AddWithValue(r.WeightGrams); cmd.Parameters.AddWithValue((object?)r.ImagePath ?? "Images/noimage.jpg"); cmd.Parameters.AddWithValue(r.CategoryId);
        var id = (int)(await cmd.ExecuteScalarAsync(ct) ?? 0);
        return ResponseData<GummiCandy>.Success(new GummiCandy { Id=id, Name=r.Name, Description=r.Description, Price=r.Price, WeightGrams=r.WeightGrams, CategoryId=r.CategoryId, Image=r.ImagePath ?? "Images/noimage.jpg" });
    }
}
