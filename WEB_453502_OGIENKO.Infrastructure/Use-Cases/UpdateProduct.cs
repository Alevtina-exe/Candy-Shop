using MediatR;
using Npgsql;
using WEB_453502_OGIENKO.Domain.Entities;
using WEB_453502_OGIENKO.Domain.Models;

namespace WEB_453502_OGIENKO.Infrastructure.Use_Cases;

public sealed record UpdateProduct(int Id, string Name, string Description, decimal Price, decimal WeightGrams, int CategoryId, string? NewImagePath) : IRequest<ResponseData<GummiCandy>>;

public sealed class UpdateGummiCandyHandler(NpgsqlDataSource dataSource) : IRequestHandler<UpdateProduct, ResponseData<GummiCandy>>
{
    public async Task<ResponseData<GummiCandy>> Handle(UpdateProduct r, CancellationToken ct)
    {
        const string sql = "UPDATE product SET name=$2,description=$3,price=$4,weight_grams=$5,category_id=$6,image_url=COALESCE($7,image_url) WHERE id=$1 RETURNING image_url";
        await using var cmd = dataSource.CreateCommand(sql);
        cmd.Parameters.AddWithValue(r.Id); cmd.Parameters.AddWithValue(r.Name); cmd.Parameters.AddWithValue(r.Description); cmd.Parameters.AddWithValue(r.Price); cmd.Parameters.AddWithValue(r.WeightGrams); cmd.Parameters.AddWithValue(r.CategoryId); cmd.Parameters.AddWithValue((object?)r.NewImagePath ?? DBNull.Value);
        var image = await cmd.ExecuteScalarAsync(ct) as string;
        if (image is null) return ResponseData<GummiCandy>.Error("Объект не найден");
        return ResponseData<GummiCandy>.Success(new GummiCandy { Id=r.Id, Name=r.Name, Description=r.Description, Price=r.Price, WeightGrams=r.WeightGrams, CategoryId=r.CategoryId, Image=image });
    }
}
