using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Hybrid;
using Npgsql;
using WEB_453502_OGIENKO.API.Abstractions;
using WEB_453502_OGIENKO.Domain.Models;
using WEB_453502_OGIENKO.Infrastructure.Services;

namespace WEB_453502_OGIENKO.API.Features;

public static class DeleteGummiCandy
{
    public sealed class Endpoint : IEndpoint { public void MapEndpoint(IEndpointRouteBuilder app) => app.MapDelete("api/gummicandy/{id:int}", Handler).WithName("DeleteGummiCandy").WithTags("GummiCandy").RequireAuthorization("admin"); }
    public static async Task<IResult> Handler(int id,NpgsqlDataSource data,[FromServices] CurrentAppUserAccessor userAccessor,[FromServices] HybridCache cache,IWebHostEnvironment env,ILoggerFactory loggerFactory,HttpContext http,CancellationToken ct)
    {
        string? image; string? name;
        await using(var cmd=data.CreateCommand("UPDATE product SET is_active=FALSE WHERE id=$1 RETURNING image_url,name"))
        {cmd.Parameters.AddWithValue(id);await using var rd=await cmd.ExecuteReaderAsync(ct);if(!await rd.ReadAsync(ct))return TypedResults.NotFound(ResponseData<bool>.Error("Объект не найден"));image=rd.IsDBNull(0)?null:rd.GetString(0);name=rd.GetString(1);}
        var user=await userAccessor.GetOrCreateAsync(ct);
        await using(var conn=await data.OpenConnectionAsync(ct)) await AuditSql.InsertAsync(conn,null,http,user,"PRODUCT_DEACTIVATED","product",id.ToString(),new{name},ct);
        await cache.RemoveByTagAsync("catalog",ct);
        var file=LocalImageName(image);
        if(file is not null)
        {
            await using var check=data.CreateCommand("SELECT count(*) FROM product WHERE id<>$1 AND is_active AND image_url LIKE '%' || $2");check.Parameters.AddWithValue(id);check.Parameters.AddWithValue(file);
            if((long)(await check.ExecuteScalarAsync(ct)??0L)==0){var dir=Path.GetFullPath(Path.Combine(env.WebRootPath??Path.Combine(env.ContentRootPath,"wwwroot"),"Images"));var path=Path.GetFullPath(Path.Combine(dir,file));if(path.StartsWith(dir+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)&&File.Exists(path))try{File.Delete(path);}catch(Exception e) when(e is IOException or UnauthorizedAccessException){loggerFactory.CreateLogger("DeleteGummiCandy").LogWarning(e,"Не удалось удалить файл картинки товара {ProductId}",id);}}
        }
        return TypedResults.Ok(ResponseData<bool>.Success(true));
    }
    private static string? LocalImageName(string? image){if(string.IsNullOrWhiteSpace(image))return null;var path=Uri.TryCreate(image,UriKind.Absolute,out var uri)?uri.AbsolutePath:image;path=Uri.UnescapeDataString(path).Replace('\\','/').TrimStart('/');if(!path.StartsWith("Images/",StringComparison.OrdinalIgnoreCase))return null;var name=Path.GetFileName(path);return string.IsNullOrWhiteSpace(name)||name.Equals("noimage.jpg",StringComparison.OrdinalIgnoreCase)?null:name;}
}
