namespace WEB_453502_OGIENKO.UI.Services.UserAdminService;

public interface IUserAdminService
{
    Task<(IReadOnlyList<AdminUserDto> Users, string? Error)> GetUsersAsync();
    Task<AdminOperationResult> CreateUserAsync(string userName,string email,string displayName,string password,bool isAdministrator);
    Task<AdminOperationResult> UpdateUserAsync(long id,string userName,string email,string displayName,bool enabled,bool isAdministrator,string? newPassword);
    Task<AdminOperationResult> DeactivateUserAsync(long id);
}

public sealed record AdminOperationResult(bool Success,string Message);
public sealed record AdminUserDto(long Id,string UserName,string Email,string? DisplayName,bool IsActive,bool IsAdministrator,DateTimeOffset CreatedAt);
