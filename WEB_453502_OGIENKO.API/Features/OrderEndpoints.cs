using Npgsql;
using WEB_453502_OGIENKO.API.Abstractions;
using WEB_453502_OGIENKO.Domain.Models;
using WEB_453502_OGIENKO.Infrastructure.Services;

namespace WEB_453502_OGIENKO.API.Features;

public static class OrderEndpoints
{
 private static readonly Dictionary<string,string[]> Transitions=new(StringComparer.Ordinal){{"PLACED",["CONFIRMED","CANCELLED"]},{"CONFIRMED",["IN_DELIVERY","CANCELLED"]},{"IN_DELIVERY",["COMPLETED"]},{"COMPLETED",[]},{"CANCELLED",[]}};
 public sealed class Endpoint:IEndpoint{public void MapEndpoint(IEndpointRouteBuilder app){var g=app.MapGroup("api/orders").RequireAuthorization().WithTags("Orders");g.MapGet("me",GetMine);g.MapPost("",Checkout);g.MapGet("{id:long}",GetMineById);g.MapGet("{id:long}/history",GetHistory);var a=app.MapGroup("api/admin/orders").RequireAuthorization("admin").WithTags("Admin Orders");a.MapGet("",GetAll);a.MapPut("{id:long}/status",UpdateStatus);}}
 public sealed record CheckoutRequest(string DeliveryAddress,string ContactPhone);public sealed record UpdateStatusRequest(string Status,string? Comment);
 private static async Task<OrderSummary?> ReadOrder(NpgsqlConnection c,long id,long? owner,CancellationToken ct)
 {
     var sql=owner is null
         ? "SELECT id,status,created_at,total_amount,delivery_address,contact_phone FROM customer_order WHERE id=$1"
         : "SELECT id,status,created_at,total_amount,delivery_address,contact_phone FROM customer_order WHERE id=$1 AND user_id=$2";
     await using var cmd=new NpgsqlCommand(sql,c);cmd.Parameters.AddWithValue(id);if(owner is not null)cmd.Parameters.AddWithValue(owner.Value);
     await using var rd=await cmd.ExecuteReaderAsync(ct);if(!await rd.ReadAsync(ct))return null;
     var o=new OrderSummary{Id=rd.GetInt64(0),Status=rd.GetString(1),CreatedAt=rd.GetFieldValue<DateTimeOffset>(2),TotalAmount=rd.GetDecimal(3),DeliveryAddress=rd.GetString(4),ContactPhone=rd.GetString(5)};await rd.DisposeAsync();
     await using var lines=new NpgsqlCommand("SELECT product_name_snapshot,unit_price,quantity,line_total FROM order_item WHERE order_id=$1 ORDER BY id",c);lines.Parameters.AddWithValue(id);
     await using var r=await lines.ExecuteReaderAsync(ct);while(await r.ReadAsync(ct))o.Items.Add(new OrderLineSummary{ProductName=r.GetString(0),UnitPrice=r.GetDecimal(1),Quantity=r.GetInt32(2),LineTotal=r.GetDecimal(3)});return o;
 } private static async Task<IResult> Checkout(CheckoutRequest request,HttpContext http,NpgsqlDataSource data,CurrentAppUserAccessor userAccessor,CancellationToken ct)
 {
     if(string.IsNullOrWhiteSpace(request.DeliveryAddress)||request.DeliveryAddress.Length>2000||string.IsNullOrWhiteSpace(request.ContactPhone)||request.ContactPhone.Length>40)
         return Results.BadRequest(new{error="Укажите адрес доставки и контактный телефон."});
     if(http.User.IsInRole("POWER-USER"))return Results.Forbid();
     var user=await userAccessor.GetOrCreateAsync(ct);if(user is null||!user.IsActive)return Results.Unauthorized();
     await using var connection=await data.OpenConnectionAsync(ct);await using var tx=await connection.BeginTransactionAsync(ct);
     await using(var lockUser=new NpgsqlCommand("SELECT id FROM app_user WHERE id=$1 FOR UPDATE",connection,tx)){lockUser.Parameters.AddWithValue(user.Id);await lockUser.ExecuteScalarAsync(ct);}
     long? cartId=null;
     await using(var findCart=new NpgsqlCommand("SELECT id FROM cart WHERE user_id=$1 AND status='ACTIVE' FOR UPDATE",connection,tx))
     {findCart.Parameters.AddWithValue(user.Id);var value=await findCart.ExecuteScalarAsync(ct);if(value is not null)cartId=(long)value;}
     if(cartId is null)return Results.BadRequest(new{error="Нельзя оформить пустую корзину."});

     // Lock every product in the cart so deactivation cannot race with checkout validation.
     await using(var lockProducts=new NpgsqlCommand("SELECT p.id FROM cart_item ci JOIN product p ON p.id=ci.product_id WHERE ci.cart_id=$1 ORDER BY p.id FOR SHARE OF p",connection,tx))
     {lockProducts.Parameters.AddWithValue(cartId.Value);await using var reader=await lockProducts.ExecuteReaderAsync(ct);while(await reader.ReadAsync(ct)){} }
     await using(var inactiveCount=new NpgsqlCommand("SELECT count(*) FROM cart_item ci JOIN product p ON p.id=ci.product_id WHERE ci.cart_id=$1 AND NOT p.is_active",connection,tx))
     {inactiveCount.Parameters.AddWithValue(cartId.Value);if((long)(await inactiveCount.ExecuteScalarAsync(ct)??0L)>0)return Results.Conflict(new{error="В корзине есть недоступные товары."});}
     await using(var activeCount=new NpgsqlCommand("SELECT count(*) FROM cart_item ci JOIN product p ON p.id=ci.product_id WHERE ci.cart_id=$1 AND p.is_active",connection,tx))
     {activeCount.Parameters.AddWithValue(cartId.Value);if((long)(await activeCount.ExecuteScalarAsync(ct)??0L)==0)return Results.BadRequest(new{error="Нельзя оформить пустую корзину."});}

     long orderId;
     await using(var createOrder=new NpgsqlCommand("INSERT INTO customer_order(user_id,cart_id,status,total_amount,delivery_address,contact_phone) SELECT $1,c.id,'PLACED',SUM(p.price*ci.quantity),$2,$3 FROM cart c JOIN cart_item ci ON ci.cart_id=c.id JOIN product p ON p.id=ci.product_id AND p.is_active WHERE c.id=$4 AND c.user_id=$1 AND c.status='ACTIVE' GROUP BY c.id RETURNING id",connection,tx))
     {
         createOrder.Parameters.AddWithValue(user.Id);createOrder.Parameters.AddWithValue(request.DeliveryAddress.Trim());createOrder.Parameters.AddWithValue(request.ContactPhone.Trim());createOrder.Parameters.AddWithValue(cartId.Value);
         var created=await createOrder.ExecuteScalarAsync(ct);if(created is null)return Results.Conflict(new{error="Корзина уже закрыта или недоступна."});orderId=(long)created;
     }
     await using(var insertItems=new NpgsqlCommand("INSERT INTO order_item(order_id,product_id,product_name_snapshot,unit_price,quantity,line_total) SELECT $1,p.id,p.name,p.price,ci.quantity,p.price*ci.quantity FROM cart_item ci JOIN product p ON p.id=ci.product_id WHERE ci.cart_id=$2 AND p.is_active",connection,tx))
     {insertItems.Parameters.AddWithValue(orderId);insertItems.Parameters.AddWithValue(cartId.Value);await insertItems.ExecuteNonQueryAsync(ct);}
     await using(var insertHistory=new NpgsqlCommand("INSERT INTO order_status_history(order_id,old_status,new_status,changed_by_user_id,changed_by_name_snapshot,comment) VALUES($1,NULL,'PLACED',$2,$3,'Заказ оформлен покупателем')",connection,tx))
     {insertHistory.Parameters.AddWithValue(orderId);insertHistory.Parameters.AddWithValue(user.Id);insertHistory.Parameters.AddWithValue(user.UserName);await insertHistory.ExecuteNonQueryAsync(ct);}
     await using(var closeCart=new NpgsqlCommand("UPDATE cart SET status='CHECKED_OUT' WHERE id=$1 AND user_id=$2 AND status='ACTIVE'",connection,tx))
     {closeCart.Parameters.AddWithValue(cartId.Value);closeCart.Parameters.AddWithValue(user.Id);if(await closeCart.ExecuteNonQueryAsync(ct)!=1)return Results.Conflict(new{error="Корзина уже закрыта или недоступна."});}
     await AuditSql.InsertAsync(connection,tx,http,user,"ORDER_CREATED","customer_order",orderId.ToString(),null,ct);
     await tx.CommitAsync(ct);var result=await ReadOrder(connection,orderId,user.Id,ct);return Results.Created($"/api/orders/{orderId}",result);
 } private static async Task<IResult> GetMine(NpgsqlDataSource d,CurrentAppUserAccessor ua,CancellationToken ct){var u=await ua.GetOrCreateAsync(ct);if(u is null||!u.IsActive)return Results.Unauthorized();await using var c=await d.OpenConnectionAsync(ct);var ids=new List<long>();await using(var q=new NpgsqlCommand("SELECT id FROM customer_order WHERE user_id=$1 ORDER BY created_at DESC",c)){q.Parameters.AddWithValue(u.Id);await using var r=await q.ExecuteReaderAsync(ct);while(await r.ReadAsync(ct))ids.Add(r.GetInt64(0));}var list=new List<OrderSummary>();foreach(var id in ids){var o=await ReadOrder(c,id,u.Id,ct);if(o is not null)list.Add(o);}return Results.Ok(list);}
 private static async Task<IResult> GetMineById(long id,NpgsqlDataSource d,CurrentAppUserAccessor ua,CancellationToken ct){var u=await ua.GetOrCreateAsync(ct);if(u is null||!u.IsActive)return Results.Unauthorized();await using var c=await d.OpenConnectionAsync(ct);var o=await ReadOrder(c,id,u.Id,ct);return o is null?Results.NotFound():Results.Ok(o);}
 private static async Task<IResult> GetHistory(long id,NpgsqlDataSource d,CurrentAppUserAccessor ua,CancellationToken ct){var u=await ua.GetOrCreateAsync(ct);if(u is null||!u.IsActive)return Results.Unauthorized();var rows=new List<OrderStatusEventSummary>();await using var c=await d.OpenConnectionAsync(ct);await using var q=new NpgsqlCommand("SELECT h.old_status,h.new_status,h.changed_at,h.changed_by_name_snapshot,h.comment FROM order_status_history h WHERE h.order_id=$1 AND EXISTS(SELECT 1 FROM customer_order o WHERE o.id=h.order_id AND o.user_id=$2) ORDER BY h.changed_at",c);q.Parameters.AddWithValue(id);q.Parameters.AddWithValue(u.Id);await using var rd=await q.ExecuteReaderAsync(ct);while(await rd.ReadAsync(ct))rows.Add(new(){OldStatus=rd.IsDBNull(0)?null:rd.GetString(0),NewStatus=rd.GetString(1),ChangedAt=rd.GetFieldValue<DateTimeOffset>(2),UserName=rd.IsDBNull(3)?null:rd.GetString(3),Comment=rd.IsDBNull(4)?null:rd.GetString(4)});return Results.Ok(rows);}
 private static async Task<IResult> GetAll(string? status,int pageNo,int pageSize,NpgsqlDataSource d,CancellationToken ct)
 {
     pageNo=Math.Max(1,pageNo);pageSize=Math.Clamp(pageSize,1,100);
     await using var c=await d.OpenConnectionAsync(ct);var ids=new List<long>();
     var sql=string.IsNullOrWhiteSpace(status)
         ? "SELECT id FROM customer_order ORDER BY created_at DESC OFFSET $1 LIMIT $2"
         : "SELECT id FROM customer_order WHERE status=$1 ORDER BY created_at DESC OFFSET $2 LIMIT $3";
     await using(var q=new NpgsqlCommand(sql,c))
     {
         if(string.IsNullOrWhiteSpace(status)){q.Parameters.AddWithValue((pageNo-1)*pageSize);q.Parameters.AddWithValue(pageSize);}
         else{q.Parameters.AddWithValue(status.Trim());q.Parameters.AddWithValue((pageNo-1)*pageSize);q.Parameters.AddWithValue(pageSize);}
         await using var r=await q.ExecuteReaderAsync(ct);while(await r.ReadAsync(ct))ids.Add(r.GetInt64(0));
     }
     var result=new List<OrderSummary>();foreach(var id in ids){var o=await ReadOrder(c,id,null,ct);if(o is not null)result.Add(o);}return Results.Ok(result);
 }
 private static async Task<IResult> UpdateStatus(long id,UpdateStatusRequest request,HttpContext http,NpgsqlDataSource d,CurrentAppUserAccessor ua,CancellationToken ct){var u=await ua.GetOrCreateAsync(ct);if(u is null||!u.IsActive)return Results.Unauthorized();var next=request.Status.Trim().ToUpperInvariant();if(!Transitions.ContainsKey(next))return Results.BadRequest(new{error="Неизвестный статус заказа."});await using var c=await d.OpenConnectionAsync(ct);await using var tx=await c.BeginTransactionAsync(ct);string? old;await using(var q=new NpgsqlCommand("SELECT status FROM customer_order WHERE id=$1 FOR UPDATE",c,tx)){q.Parameters.AddWithValue(id);old=await q.ExecuteScalarAsync(ct) as string;}if(old is null)return Results.NotFound();if(!Transitions[old].Contains(next))return Results.Conflict(new{error=$"Переход {old} → {next} недопустим."});await using(var q=new NpgsqlCommand("WITH changed AS (UPDATE customer_order SET status=$2,updated_at=CURRENT_TIMESTAMP WHERE id=$1 RETURNING id) INSERT INTO order_status_history(order_id,old_status,new_status,changed_by_user_id,changed_by_name_snapshot,comment) SELECT id,$3,$2,$4,$5,$6 FROM changed",c,tx)){q.Parameters.AddWithValue(id);q.Parameters.AddWithValue(next);q.Parameters.AddWithValue(old);q.Parameters.AddWithValue(u.Id);q.Parameters.AddWithValue(u.UserName);q.Parameters.AddWithValue((object?)request.Comment?.Trim()??DBNull.Value);await q.ExecuteNonQueryAsync(ct);}await AuditSql.InsertAsync(c,tx,http,u,"ORDER_STATUS_CHANGED","customer_order",id.ToString(),new{oldStatus=old,newStatus=next},ct);await tx.CommitAsync(ct);return Results.Ok(await ReadOrder(c,id,null,ct));}
}
