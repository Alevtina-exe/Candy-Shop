using Npgsql;
using WEB_453502_OGIENKO.API.Abstractions;
using WEB_453502_OGIENKO.Domain.Models;
using WEB_453502_OGIENKO.Infrastructure.Services;

namespace WEB_453502_OGIENKO.API.Features;

public static class CartEndpoints
{
 public sealed class Endpoint:IEndpoint{public void MapEndpoint(IEndpointRouteBuilder app){var g=app.MapGroup("api/cart").RequireAuthorization().WithTags("Cart");g.MapGet("me",GetMine);g.MapPost("items/{productId:int}",AddItem);g.MapPut("items/{productId:int}",SetQuantity);g.MapDelete("items/{productId:int}",RemoveItem);g.MapDelete("items",Clear);}}
 public sealed record QuantityRequest(int Quantity);
 private static async Task<long?> ActiveCart(NpgsqlConnection c,long user,NpgsqlTransaction? tx,CancellationToken ct){await using var cmd=new NpgsqlCommand("SELECT id FROM cart WHERE user_id=$1 AND status='ACTIVE'",c,tx);cmd.Parameters.AddWithValue(user);var v=await cmd.ExecuteScalarAsync(ct);return v is null?null:(long)v;}
 private static async Task<CartSummary> Read(NpgsqlConnection c,long id,NpgsqlTransaction? tx,CancellationToken ct){var result=new CartSummary{Id=id};await using var cmd=new NpgsqlCommand("SELECT ci.product_id,p.name,p.description,p.image_url,p.price,ci.quantity FROM cart_item ci JOIN product p ON p.id=ci.product_id WHERE ci.cart_id=$1 ORDER BY p.name",c,tx);cmd.Parameters.AddWithValue(id);await using var rd=await cmd.ExecuteReaderAsync(ct);while(await rd.ReadAsync(ct))result.Items.Add(new CartLineSummary{ProductId=rd.GetInt32(0),Name=rd.GetString(1),Description=rd.GetString(2),Image=rd.IsDBNull(3)?null:rd.GetString(3),UnitPrice=rd.GetDecimal(4),Quantity=rd.GetInt32(5)});return result;}
 private static async Task<IResult> GetMine(NpgsqlDataSource data,CurrentAppUserAccessor ua,CancellationToken ct){var u=await ua.GetOrCreateAsync(ct);if(u is null||!u.IsActive)return Results.Unauthorized();await using var c=await data.OpenConnectionAsync(ct);var id=await ActiveCart(c,u.Id,null,ct);return Results.Ok(id is null?new CartSummary():await Read(c,id.Value,null,ct));}
 private static async Task<IResult> AddItem(int productId,QuantityRequest req,HttpContext http,NpgsqlDataSource data,CurrentAppUserAccessor ua,CancellationToken ct){if(http.User.IsInRole("POWER-USER"))return Results.Forbid();if(req.Quantity is <1 or >100)return Results.BadRequest(new{error="Количество должно быть от 1 до 100."});var u=await ua.GetOrCreateAsync(ct);if(u is null||!u.IsActive)return Results.Unauthorized();await using var c=await data.OpenConnectionAsync(ct);await using var tx=await c.BeginTransactionAsync(ct);await using(var check=new NpgsqlCommand("SELECT is_active FROM product WHERE id=$1",c,tx)){check.Parameters.AddWithValue(productId);if(await check.ExecuteScalarAsync(ct) is not true)return Results.NotFound(new{error="Товар не найден или недоступен."});}long cart;await using(var mk=new NpgsqlCommand("INSERT INTO cart(user_id,status) VALUES($1,'ACTIVE') ON CONFLICT(user_id) WHERE status='ACTIVE' DO UPDATE SET updated_at=cart.updated_at RETURNING id",c,tx)){mk.Parameters.AddWithValue(u.Id);cart=(long)(await mk.ExecuteScalarAsync(ct)??0L);}await using(var lockCart=new NpgsqlCommand("SELECT id FROM cart WHERE id=$1 AND status='ACTIVE' FOR UPDATE",c,tx)){lockCart.Parameters.AddWithValue(cart);if(await lockCart.ExecuteScalarAsync(ct)is null)return Results.Conflict(new{error="Корзина уже оформляется или недоступна."});}await using(var add=new NpgsqlCommand("INSERT INTO cart_item(cart_id,product_id,quantity) VALUES($1,$2,$3) ON CONFLICT(cart_id,product_id) DO UPDATE SET quantity=cart_item.quantity+EXCLUDED.quantity WHERE cart_item.quantity+EXCLUDED.quantity<=100",c,tx)){add.Parameters.AddWithValue(cart);add.Parameters.AddWithValue(productId);add.Parameters.AddWithValue(req.Quantity);if(await add.ExecuteNonQueryAsync(ct)==0)return Results.BadRequest(new{error="В корзине допускается не более 100 единиц одного товара."});}await using(var upd=new NpgsqlCommand("UPDATE cart SET updated_at=CURRENT_TIMESTAMP WHERE id=$1",c,tx)){upd.Parameters.AddWithValue(cart);await upd.ExecuteNonQueryAsync(ct);}await AuditSql.InsertAsync(c,tx,http,u,"CART_ITEM_ADDED","cart",cart.ToString(),new{productId,quantity=req.Quantity},ct);await tx.CommitAsync(ct);return Results.Ok(await Read(c,cart,null,ct));}
 private static async Task<IResult> SetQuantity(int productId,QuantityRequest req,HttpContext http,NpgsqlDataSource data,CurrentAppUserAccessor ua,CancellationToken ct){if(req.Quantity is <0 or >100)return Results.BadRequest(new{error="Количество должно быть от 0 до 100."});return await Change(productId,req.Quantity,false,http,data,ua,ct);}
 private static async Task<IResult> RemoveItem(int productId,HttpContext http,NpgsqlDataSource data,CurrentAppUserAccessor ua,CancellationToken ct)=>await Change(productId,0,true,http,data,ua,ct);
 private static async Task<IResult> Change(int p,int q,bool remove,HttpContext http,NpgsqlDataSource data,CurrentAppUserAccessor ua,CancellationToken ct)
 {
     if(http.User.IsInRole("POWER-USER"))return Results.Forbid();
     var u=await ua.GetOrCreateAsync(ct);if(u is null||!u.IsActive)return Results.Unauthorized();
     await using var c=await data.OpenConnectionAsync(ct);await using var tx=await c.BeginTransactionAsync(ct);
     var cart=await ActiveCart(c,u.Id,tx,ct);if(cart is null)return Results.NotFound(new{error="Активная корзина не найдена."});
     await using(var lockCart=new NpgsqlCommand("SELECT id FROM cart WHERE id=$1 AND status='ACTIVE' FOR UPDATE",c,tx)){lockCart.Parameters.AddWithValue(cart.Value);if(await lockCart.ExecuteScalarAsync(ct)is null)return Results.Conflict(new{error="Корзина уже оформляется или недоступна."});}
     await using(var cmd=new NpgsqlCommand(remove||q==0?"DELETE FROM cart_item WHERE cart_id=$1 AND product_id=$2":"UPDATE cart_item SET quantity=$3 WHERE cart_id=$1 AND product_id=$2",c,tx)){cmd.Parameters.AddWithValue(cart.Value);cmd.Parameters.AddWithValue(p);if(!remove&&q>0)cmd.Parameters.AddWithValue(q);if(await cmd.ExecuteNonQueryAsync(ct)==0)return Results.NotFound(new{error="Позиция не найдена в корзине."});}
     await using(var upd=new NpgsqlCommand("UPDATE cart SET updated_at=CURRENT_TIMESTAMP WHERE id=$1",c,tx)){upd.Parameters.AddWithValue(cart.Value);await upd.ExecuteNonQueryAsync(ct);}
     await AuditSql.InsertAsync(c,tx,http,u,remove||q==0?"CART_ITEM_REMOVED":"CART_ITEM_UPDATED","cart",cart.ToString(),new{productId=p,quantity=q},ct);
     var result=await Read(c,cart.Value,tx,ct);await tx.CommitAsync(ct);return Results.Ok(result);
 }
 private static async Task<IResult> Clear(HttpContext http,NpgsqlDataSource data,CurrentAppUserAccessor ua,CancellationToken ct)
 {
     if(http.User.IsInRole("POWER-USER"))return Results.Forbid();
     var u=await ua.GetOrCreateAsync(ct);if(u is null||!u.IsActive)return Results.Unauthorized();
     await using var c=await data.OpenConnectionAsync(ct);await using var tx=await c.BeginTransactionAsync(ct);
     var cart=await ActiveCart(c,u.Id,tx,ct);if(cart is null)return Results.Ok(new CartSummary());
     await using(var lockCart=new NpgsqlCommand("SELECT id FROM cart WHERE id=$1 AND status='ACTIVE' FOR UPDATE",c,tx)){lockCart.Parameters.AddWithValue(cart.Value);if(await lockCart.ExecuteScalarAsync(ct)is null)return Results.Conflict(new{error="Корзина уже оформляется или недоступна."});}
     await using(var cmd=new NpgsqlCommand("DELETE FROM cart_item WHERE cart_id=$1",c,tx)){cmd.Parameters.AddWithValue(cart.Value);await cmd.ExecuteNonQueryAsync(ct);}
     await AuditSql.InsertAsync(c,tx,http,u,"CART_CLEARED","cart",cart.ToString(),null,ct);
     await tx.CommitAsync(ct);return Results.Ok(new CartSummary{Id=cart.Value});
 }
}
