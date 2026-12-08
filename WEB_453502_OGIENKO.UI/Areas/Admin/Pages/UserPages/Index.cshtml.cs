using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using WEB_453502_OGIENKO.UI.Services.UserAdminService;

namespace WEB_453502_OGIENKO.UI.Areas.Admin.Pages.UserPages;

public class IndexModel(IUserAdminService adminService):PageModel
{
    public IReadOnlyList<AdminUserDto> Users{get;private set;}=[];
    [TempData] public string? Message{get;set;}
    public async Task OnGetAsync()=>await LoadUsersAsync();

    public async Task<IActionResult> OnPostCreateAsync(string userName,string email,string? displayName,string password,bool isAdministrator)
    {
        if(string.IsNullOrWhiteSpace(userName)||string.IsNullOrWhiteSpace(email)||password.Length<12)
        {Message="Укажите имя, email и пароль не короче 12 символов.";return RedirectToPage();}
        var result=await adminService.CreateUserAsync(userName,email,displayName??string.Empty,password,isAdministrator);Message=result.Message;return RedirectToPage();
    }

    public async Task<IActionResult> OnPostUpdateAsync(long id,string userName,string email,string? displayName,bool enabled,bool isAdministrator,string? newPassword)
    {
        if(IsCurrentUser(id)&&(!enabled||!isAdministrator)){Message="Нельзя отключить или лишить роли администратора свою учётную запись.";return RedirectToPage();}
        var result=await adminService.UpdateUserAsync(id,userName,email,displayName??string.Empty,enabled,isAdministrator,newPassword);Message=result.Message;return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteAsync(long id)
    {
        if(IsCurrentUser(id)){Message="Нельзя деактивировать собственную учётную запись.";return RedirectToPage();}
        var result=await adminService.DeactivateUserAsync(id);Message=result.Message;return RedirectToPage();
    }

    private bool IsCurrentUser(long id)=>long.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier),out var currentId)&&currentId==id;
    private async Task LoadUsersAsync(){var result=await adminService.GetUsersAsync();Users=result.Users;if(result.Error is not null)Message=$"Не удалось загрузить пользователей: {result.Error}";}
}
