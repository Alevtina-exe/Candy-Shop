using System.Net.Mail;
using Microsoft.AspNetCore.Identity;
using Npgsql;
using WEB_453502_OGIENKO.API.Abstractions;
using WEB_453502_OGIENKO.Domain.Entities;
using WEB_453502_OGIENKO.Infrastructure.Services;

namespace WEB_453502_OGIENKO.API.Features;

public static class AdminUserEndpoints
{
    private static readonly PasswordHasher<AppUser> Hasher = new();
    public sealed record CreateUserRequest(string UserName, string Email, string? DisplayName, string Password, bool IsAdministrator);
    public sealed record UpdateUserRequest(string UserName, string Email, string? DisplayName, bool IsActive, bool IsAdministrator, string? NewPassword);
    public sealed record UserDto(long Id, string UserName, string Email, string? DisplayName, bool IsActive, bool IsAdministrator, DateTimeOffset CreatedAt);

    public sealed class Endpoint : IEndpoint
    {
        public void MapEndpoint(IEndpointRouteBuilder app)
        {
            var group = app.MapGroup("api/admin/users").RequireAuthorization("admin").WithTags("Admin Users");
            group.MapGet("", GetUsers);
            group.MapPost("", CreateUser);
            group.MapPut("{id:long}", UpdateUser);
            group.MapDelete("{id:long}", DeactivateUser);
        }
    }

    private static async Task<IResult> GetUsers(NpgsqlDataSource data, CancellationToken ct)
    {
        var users = new List<UserDto>();
        await using var cmd = data.CreateCommand("SELECT u.id,u.user_name,u.email,u.display_name,u.is_active,COALESCE(bool_or(r.name='Administrator'),FALSE),u.created_at FROM app_user u LEFT JOIN user_role ur ON ur.user_id=u.id LEFT JOIN app_role r ON r.id=ur.role_id GROUP BY u.id ORDER BY u.created_at DESC");
        await using var reader = await cmd.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct)) users.Add(new(reader.GetInt64(0),reader.GetString(1),reader.GetString(2),reader.IsDBNull(3)?null:reader.GetString(3),reader.GetBoolean(4),reader.GetBoolean(5),reader.GetFieldValue<DateTimeOffset>(6)));
        return Results.Ok(users);
    }

    private static async Task<IResult> CreateUser(CreateUserRequest request, HttpContext http, NpgsqlDataSource data,
        CurrentAppUserAccessor userAccessor, CancellationToken ct)
    {
        if (!ValidProfile(request.UserName, request.Email) || !StrongPassword(request.Password))
            return Results.BadRequest(new { error = "Проверьте имя, email и пароль (не менее 12 символов, заглавная и строчная буквы, цифра)." });
        var actor = await userAccessor.GetOrCreateAsync(ct);
        if (actor is null) return Results.Unauthorized();
        var user = new AppUser { AuthSubject=$"local:{Guid.NewGuid():N}",UserName=request.UserName.Trim(),Email=request.Email.Trim().ToLowerInvariant(),DisplayName=request.DisplayName?.Trim(),IsActive=true };
        user.PasswordHash=Hasher.HashPassword(user,request.Password);
        await using var connection=await data.OpenConnectionAsync(ct);await using var tx=await connection.BeginTransactionAsync(ct);
        try
        {
            await using(var insert=new NpgsqlCommand("INSERT INTO app_user(auth_subject,user_name,email,display_name,password_hash) VALUES($1,$2,$3,$4,$5) RETURNING id,created_at",connection,tx))
            {insert.Parameters.AddWithValue(user.AuthSubject);insert.Parameters.AddWithValue(user.UserName);insert.Parameters.AddWithValue(user.Email);insert.Parameters.AddWithValue((object?)user.DisplayName??DBNull.Value);insert.Parameters.AddWithValue(user.PasswordHash);await using var rd=await insert.ExecuteReaderAsync(ct);await rd.ReadAsync(ct);user.Id=rd.GetInt64(0);user.CreatedAt=rd.GetFieldValue<DateTimeOffset>(1);}
            var roleName=request.IsAdministrator?"Administrator":"Customer";
            await using(var role=new NpgsqlCommand("INSERT INTO user_role(user_id,role_id,assigned_by) SELECT $1,id,$3 FROM app_role WHERE name=$2",connection,tx)){role.Parameters.AddWithValue(user.Id);role.Parameters.AddWithValue(roleName);role.Parameters.AddWithValue(actor.Id);if(await role.ExecuteNonQueryAsync(ct)==0)return Results.Problem("Роль не найдена.",statusCode:500);}
            await AuditSql.InsertAsync(connection,tx,http,actor,"USER_CREATED","app_user",user.Id.ToString(),new{user.UserName,user.Email,role=roleName},ct);
            await tx.CommitAsync(ct);return Results.Created($"/api/admin/users/{user.Id}",new UserDto(user.Id,user.UserName,user.Email,user.DisplayName,true,request.IsAdministrator,user.CreatedAt));
        }
        catch(PostgresException ex) when(ex.SqlState=="23505"){return Results.Conflict(new{error="Пользователь с таким логином или email уже существует."});}
    }

    private static async Task<IResult> UpdateUser(long id,UpdateUserRequest request,HttpContext http,NpgsqlDataSource data,
        CurrentAppUserAccessor userAccessor,CancellationToken ct)
    {
        if(!ValidProfile(request.UserName,request.Email)||(request.NewPassword is not null&&!StrongPassword(request.NewPassword)))return Results.BadRequest(new{error="Проверьте имя, email и новый пароль."});
        var actor=await userAccessor.GetOrCreateAsync(ct);if(actor is null)return Results.Unauthorized();
        if(actor.Id==id&&(!request.IsActive||!request.IsAdministrator))return Results.BadRequest(new{error="Нельзя отключить или лишить роли администратора свою учётную запись."});
        await using var connection=await data.OpenConnectionAsync(ct);await using var tx=await connection.BeginTransactionAsync(ct);
        AppUser? user;
        await using(var find=new NpgsqlCommand("SELECT id,auth_subject,user_name,email,display_name,password_hash,is_active,token_version,created_at FROM app_user WHERE id=$1 FOR UPDATE",connection,tx))
        {find.Parameters.AddWithValue(id);await using var rd=await find.ExecuteReaderAsync(ct);user=await rd.ReadAsync(ct)?new AppUser{Id=rd.GetInt64(0),AuthSubject=rd.GetString(1),UserName=rd.GetString(2),Email=rd.GetString(3),DisplayName=rd.IsDBNull(4)?null:rd.GetString(4),PasswordHash=rd.IsDBNull(5)?null:rd.GetString(5),IsActive=rd.GetBoolean(6),TokenVersion=rd.GetInt32(7),CreatedAt=rd.GetFieldValue<DateTimeOffset>(8)}:null;}
        if(user is null)return Results.NotFound();
        var roleName=request.IsAdministrator?"Administrator":"Customer";
        var passwordHash=request.NewPassword is null?user.PasswordHash:Hasher.HashPassword(user,request.NewPassword);
        await using(var update=new NpgsqlCommand("UPDATE app_user SET user_name=$2,email=$3,display_name=$4,is_active=$5,password_hash=$6,token_version=token_version+1,updated_at=CURRENT_TIMESTAMP WHERE id=$1",connection,tx)){update.Parameters.AddWithValue(id);update.Parameters.AddWithValue(request.UserName.Trim());update.Parameters.AddWithValue(request.Email.Trim().ToLowerInvariant());update.Parameters.AddWithValue((object?)request.DisplayName?.Trim()??DBNull.Value);update.Parameters.AddWithValue(request.IsActive);update.Parameters.AddWithValue((object?)passwordHash??DBNull.Value);await update.ExecuteNonQueryAsync(ct);}
        await using(var remove=new NpgsqlCommand("DELETE FROM user_role WHERE user_id=$1",connection,tx)){remove.Parameters.AddWithValue(id);await remove.ExecuteNonQueryAsync(ct);}
        await using(var add=new NpgsqlCommand("INSERT INTO user_role(user_id,role_id,assigned_by) SELECT $1,id,$3 FROM app_role WHERE name=$2",connection,tx)){add.Parameters.AddWithValue(id);add.Parameters.AddWithValue(roleName);add.Parameters.AddWithValue(actor.Id);await add.ExecuteNonQueryAsync(ct);}
        await using(var revoke=new NpgsqlCommand("UPDATE auth_refresh_token SET revoked_at=CURRENT_TIMESTAMP,revoked_ip=$2 WHERE user_id=$1 AND revoked_at IS NULL",connection,tx)){revoke.Parameters.AddWithValue(id);revoke.Parameters.AddWithValue((object?)http.Connection.RemoteIpAddress?.ToString()??DBNull.Value);await revoke.ExecuteNonQueryAsync(ct);}
        await AuditSql.InsertAsync(connection,tx,http,actor,"USER_UPDATED","app_user",id.ToString(),new{request.UserName,request.Email,request.IsActive,role=roleName,passwordChanged=request.NewPassword is not null},ct);await tx.CommitAsync(ct);
        return Results.Ok(new UserDto(id,request.UserName.Trim(),request.Email.Trim().ToLowerInvariant(),request.DisplayName,request.IsActive,request.IsAdministrator,user.CreatedAt));
    }

    private static async Task<IResult> DeactivateUser(long id,HttpContext http,NpgsqlDataSource data,CurrentAppUserAccessor userAccessor,CancellationToken ct)
    {
        var actor=await userAccessor.GetOrCreateAsync(ct);if(actor is null)return Results.Unauthorized();if(actor.Id==id)return Results.BadRequest(new{error="Нельзя деактивировать собственную учётную запись."});
        await using var connection=await data.OpenConnectionAsync(ct);await using var tx=await connection.BeginTransactionAsync(ct);
        await using(var update=new NpgsqlCommand("UPDATE app_user SET is_active=FALSE,token_version=token_version+1,updated_at=CURRENT_TIMESTAMP WHERE id=$1",connection,tx)){update.Parameters.AddWithValue(id);if(await update.ExecuteNonQueryAsync(ct)==0)return Results.NotFound();}
        await using(var revoke=new NpgsqlCommand("UPDATE auth_refresh_token SET revoked_at=CURRENT_TIMESTAMP,revoked_ip=$2 WHERE user_id=$1 AND revoked_at IS NULL",connection,tx)){revoke.Parameters.AddWithValue(id);revoke.Parameters.AddWithValue((object?)http.Connection.RemoteIpAddress?.ToString()??DBNull.Value);await revoke.ExecuteNonQueryAsync(ct);}
        await AuditSql.InsertAsync(connection,tx,http,actor,"USER_DEACTIVATED","app_user",id.ToString(),null,ct);await tx.CommitAsync(ct);return Results.NoContent();
    }

    private static bool ValidProfile(string? userName,string? email)=>!string.IsNullOrWhiteSpace(userName)&&userName.Trim().Length<=100&&MailAddress.TryCreate(email?.Trim(),out _)&&(email?.Trim().Length??0)<=320;
    private static bool StrongPassword(string? password)=>password is {Length:>=12}&&password.Any(char.IsLower)&&password.Any(char.IsUpper)&&password.Any(char.IsDigit);
}
