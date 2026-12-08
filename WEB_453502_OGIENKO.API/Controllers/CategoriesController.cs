using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using WEB_453502_OGIENKO.Domain.Entities;
using WEB_453502_OGIENKO.Infrastructure.Services;

namespace WEB_453502_OGIENKO.API.Controllers;

[Route("api/[controller]")]
[ApiController]
[Authorize]
public class CategoriesController(NpgsqlDataSource data, CurrentAppUserAccessor userAccessor) : ControllerBase
{
    [HttpGet, AllowAnonymous]
    public async Task<ActionResult<IEnumerable<GummiCategory>>> GetCategories(CancellationToken ct)
    {
        var result = new List<GummiCategory>();
        await using var cmd = data.CreateCommand("SELECT id,name,normalized_name,is_active FROM category WHERE is_active ORDER BY name");
        await using var rd = await cmd.ExecuteReaderAsync(ct);
        while (await rd.ReadAsync(ct)) result.Add(new GummiCategory { Id=rd.GetInt32(0), Name=rd.GetString(1), NormalizedName=rd.GetString(2), IsActive=rd.GetBoolean(3) });
        return result;
    }

    [HttpGet("{id:int}"), AllowAnonymous]
    public async Task<ActionResult<GummiCategory>> GetGummiCategory(int id, CancellationToken ct)
    {
        await using var cmd=data.CreateCommand("SELECT id,name,normalized_name,is_active FROM category WHERE id=$1 AND is_active"); cmd.Parameters.AddWithValue(id);
        await using var rd=await cmd.ExecuteReaderAsync(ct); if(!await rd.ReadAsync(ct)) return NotFound();
        return new GummiCategory { Id=rd.GetInt32(0),Name=rd.GetString(1),NormalizedName=rd.GetString(2),IsActive=rd.GetBoolean(3) };
    }

    [HttpPost, Authorize(Policy="admin")]
    public async Task<ActionResult<GummiCategory>> PostGummiCategory(GummiCategory category, CancellationToken ct)
    {
        var user = await userAccessor.GetOrCreateAsync(ct);
        await using var connection = await data.OpenConnectionAsync(ct);
        await using var tx = await connection.BeginTransactionAsync(ct);
        await using (var cmd=new NpgsqlCommand("INSERT INTO category(name,normalized_name) VALUES($1,$2) RETURNING id",connection,tx)) { cmd.Parameters.AddWithValue(category.Name); cmd.Parameters.AddWithValue(category.NormalizedName); category.Id=(int)(await cmd.ExecuteScalarAsync(ct) ?? 0); }
        await AuditSql.InsertAsync(connection,tx,HttpContext,user,"CATEGORY_CREATED","category",category.Id.ToString(),new{category.Name,category.NormalizedName},ct);
        await tx.CommitAsync(ct); return CreatedAtAction(nameof(GetGummiCategory),new{id=category.Id},category);
    }

    [HttpPut("{id:int}"), Authorize(Policy="admin")]
    public async Task<IActionResult> PutGummiCategory(int id, GummiCategory category, CancellationToken ct)
    {
        if(id!=category.Id)return BadRequest();
        var user = await userAccessor.GetOrCreateAsync(ct);
        await using var connection = await data.OpenConnectionAsync(ct); await using var tx=await connection.BeginTransactionAsync(ct);
        await using(var cmd=new NpgsqlCommand("UPDATE category SET name=$2,normalized_name=$3,is_active=$4 WHERE id=$1",connection,tx)){cmd.Parameters.AddWithValue(id);cmd.Parameters.AddWithValue(category.Name);cmd.Parameters.AddWithValue(category.NormalizedName);cmd.Parameters.AddWithValue(category.IsActive);if(await cmd.ExecuteNonQueryAsync(ct)==0)return NotFound();}
        await AuditSql.InsertAsync(connection,tx,HttpContext,user,"CATEGORY_UPDATED","category",id.ToString(),new{category.Name,category.NormalizedName},ct);await tx.CommitAsync(ct);return NoContent();
    }

    [HttpDelete("{id:int}"), Authorize(Policy="admin")]
    public async Task<IActionResult> DeleteGummiCategory(int id, CancellationToken ct)
    {
        var user=await userAccessor.GetOrCreateAsync(ct);
        await using var connection=await data.OpenConnectionAsync(ct);await using var tx=await connection.BeginTransactionAsync(ct);
        string? name;await using(var cmd=new NpgsqlCommand("UPDATE category SET is_active=FALSE WHERE id=$1 RETURNING name",connection,tx)){cmd.Parameters.AddWithValue(id);name=await cmd.ExecuteScalarAsync(ct) as string;}if(name is null)return NotFound();
        await AuditSql.InsertAsync(connection,tx,HttpContext,user,"CATEGORY_DEACTIVATED","category",id.ToString(),new{name},ct);await tx.CommitAsync(ct);return NoContent();
    }
}
