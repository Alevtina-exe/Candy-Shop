using Microsoft.AspNetCore.Mvc;
using Npgsql;
using WEB_453502_OGIENKO.API.Abstractions;
using WEB_453502_OGIENKO.Domain.Entities;
using WEB_453502_OGIENKO.Domain.Models;

namespace WEB_453502_OGIENKO.API.Features;

public static class GetGummiCandyById
{
    public sealed class Endpoint : IEndpoint { public void MapEndpoint(IEndpointRouteBuilder app) => app.MapGet("api/gummicandy/{id:int}", Handler).WithName("GetGummiCandyById").WithTags("GummiCandy").AllowAnonymous(); }
    public static async Task<IResult> Handler(int id,[FromServices] NpgsqlDataSource data,CancellationToken ct)
    {
        await using var cmd=data.CreateCommand("SELECT id,name,description,price,weight_grams,image_url,category_id,is_active FROM product WHERE id=$1 AND is_active");cmd.Parameters.AddWithValue(id);
        await using var rd=await cmd.ExecuteReaderAsync(ct);if(!await rd.ReadAsync(ct))return TypedResults.NotFound(ResponseData<GummiCandy>.Error("Объект не найден"));
        var candy=new GummiCandy{Id=rd.GetInt32(0),Name=rd.GetString(1),Description=rd.GetString(2),Price=rd.GetDecimal(3),WeightGrams=rd.GetDecimal(4),Image=rd.IsDBNull(5)?null:rd.GetString(5),CategoryId=rd.GetInt32(6),IsActive=rd.GetBoolean(7)};
        return TypedResults.Ok(ResponseData<GummiCandy>.Success(candy));
    }
}
