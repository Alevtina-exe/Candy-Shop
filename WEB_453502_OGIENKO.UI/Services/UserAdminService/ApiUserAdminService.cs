using System.Net.Http.Json;
using WEB_453502_OGIENKO.UI.Services.Authentication;

namespace WEB_453502_OGIENKO.UI.Services.UserAdminService;

public sealed class ApiUserAdminService(HttpClient client,ITokenAccessor tokenAccessor,ILogger<ApiUserAdminService> logger):IUserAdminService
{
    public async Task<(IReadOnlyList<AdminUserDto> Users,string? Error)> GetUsersAsync()
    {
        try
        {
            await tokenAccessor.SetAuthorizationHeaderAsync(client);
            using var response=await client.GetAsync("admin/users");
            if(!response.IsSuccessStatusCode)return([],await ErrorAsync(response));
            return(await response.Content.ReadFromJsonAsync<List<AdminUserDto>>()??[],null);
        }
        catch(Exception ex){logger.LogError(ex,"Не удалось получить пользователей из API.");return([],ex.Message);}
    }

    public Task<AdminOperationResult> CreateUserAsync(string userName,string email,string displayName,string password,bool isAdministrator)
        => SendAsync(HttpMethod.Post,"admin/users",new{userName,email,displayName,password,isAdministrator},"Пользователь создан.");

    public Task<AdminOperationResult> UpdateUserAsync(long id,string userName,string email,string displayName,bool enabled,bool isAdministrator,string? newPassword)
        => SendAsync(HttpMethod.Put,$"admin/users/{id}",new{userName,email,displayName,isActive=enabled,isAdministrator,newPassword=string.IsNullOrWhiteSpace(newPassword)?null:newPassword},"Данные пользователя обновлены.");

    public Task<AdminOperationResult> DeactivateUserAsync(long id)
        => SendAsync(HttpMethod.Delete,$"admin/users/{id}",null,"Учётная запись деактивирована.");

    private async Task<AdminOperationResult> SendAsync(HttpMethod method,string path,object? body,string successMessage)
    {
        try
        {
            await tokenAccessor.SetAuthorizationHeaderAsync(client);
            using var request=new HttpRequestMessage(method,path);
            if(body is not null)request.Content=JsonContent.Create(body);
            using var response=await client.SendAsync(request);
            return response.IsSuccessStatusCode?new(true,successMessage):new(false,await ErrorAsync(response));
        }
        catch(Exception ex){logger.LogError(ex,"Не удалось выполнить операцию с пользователем.");return new(false,ex.Message);}
    }

    private static async Task<string> ErrorAsync(HttpResponseMessage response)
    {
        var text=await response.Content.ReadAsStringAsync();
        try{return System.Text.Json.JsonDocument.Parse(text).RootElement.GetProperty("error").GetString()??$"API вернул {(int)response.StatusCode}.";}
        catch{return $"API вернул {(int)response.StatusCode}.";}
    }
}
