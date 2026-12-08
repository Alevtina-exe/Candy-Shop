using MediatR;
using Npgsql;
using WEB_453502_OGIENKO.Domain.Entities;
using WEB_453502_OGIENKO.Domain.Models;

namespace WEB_453502_OGIENKO.Infrastructure.Use_Cases;

public sealed record GetListOfProducts(string? CategoryNormalizedName, int PageNo = 1, int PageSize = 12) : IRequest<ResponseData<ListModel<GummiCandy>>>;

public sealed class GetListOfProductsHandler(NpgsqlDataSource dataSource, IHttpContextAccessor http) : IRequestHandler<GetListOfProducts, ResponseData<ListModel<GummiCandy>>>
{
    public async Task<ResponseData<ListModel<GummiCandy>>> Handle(GetListOfProducts r, CancellationToken ct)
    {
        var size = Math.Clamp(r.PageSize, 1, 20);
        var hasCategory = !string.IsNullOrWhiteSpace(r.CategoryNormalizedName);
        var filter = " FROM product p JOIN category c ON c.id=p.category_id WHERE p.is_active AND c.is_active" + (hasCategory ? " AND c.normalized_name=$1" : "");
        await using var countCmd = dataSource.CreateCommand("SELECT count(*)" + filter);
        if (hasCategory) countCmd.Parameters.AddWithValue(r.CategoryNormalizedName!.Trim().ToLowerInvariant());
        var total = (long)(await countCmd.ExecuteScalarAsync(ct) ?? 0L);
        var pages = Math.Max(1, (int)Math.Ceiling(total/(double)size));
        if (r.PageNo > pages) return ResponseData<ListModel<GummiCandy>>.Error("Страница превышает общее количество страниц");
        var page = Math.Max(1,r.PageNo); var items = new List<GummiCandy>();
        var offsetParameter = hasCategory ? "$2" : "$1";
        var limitParameter = hasCategory ? "$3" : "$2";
        await using var cmd = dataSource.CreateCommand("SELECT p.id,p.name,p.description,p.price,p.weight_grams,p.image_url,p.category_id,p.is_active,c.id,c.name,c.normalized_name,c.is_active" + filter + $" ORDER BY p.name OFFSET {offsetParameter} LIMIT {limitParameter}");
        if (hasCategory) cmd.Parameters.AddWithValue(r.CategoryNormalizedName!.Trim().ToLowerInvariant());
        cmd.Parameters.AddWithValue((page-1)*size); cmd.Parameters.AddWithValue(size);
        await using var rd = await cmd.ExecuteReaderAsync(ct);
        while (await rd.ReadAsync(ct))
        {
            var item = new GummiCandy { Id=rd.GetInt32(0), Name=rd.GetString(1), Description=rd.GetString(2), Price=rd.GetDecimal(3), WeightGrams=rd.GetDecimal(4), Image=rd.IsDBNull(5)?null:rd.GetString(5), CategoryId=rd.GetInt32(6), IsActive=rd.GetBoolean(7), Category=new GummiCategory { Id=rd.GetInt32(8), Name=rd.GetString(9), NormalizedName=rd.GetString(10), IsActive=rd.GetBoolean(11) } };
            var ctx=http.HttpContext; if(ctx is not null) { var host=$"{ctx.Request.Scheme}://{ctx.Request.Host}"; item.Image=string.IsNullOrEmpty(item.Image)?$"{host}/Images/noimage.jpg":item.Image.StartsWith("http",StringComparison.OrdinalIgnoreCase)?item.Image:$"{host}/Images/{Path.GetFileName(item.Image)}"; }
            items.Add(item);
        }
        return ResponseData<ListModel<GummiCandy>>.Success(new ListModel<GummiCandy>{Items=items,CurrentPage=page,TotalPages=pages});
    }
}
