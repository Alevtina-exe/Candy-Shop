using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using System.Text;
using System.Text.Json;
using WEB_453502_OGIENKO.UI.HelperClasses;
using WEB_453502_OGIENKO.UI.Models;
using WEB_453502_OGIENKO.UI.Services;
using WEB_453502_OGIENKO.UI.Services.Authentication;

namespace WEB_453502_OGIENKO.UI.Controllers
{
    public class AccountController(
        IHttpContextAccessor contextAccessor,
        HttpClient httpClient,
        ITokenAccessor tokenAccessor,
        IOptions<KeycloakData> options,
        IFileService fileService) : Controller
    {
        [HttpGet]
        public IActionResult Register()
        {
            return View(new RegisterUserViewModel());
        }

        [HttpPost]
        [AutoValidateAntiforgeryToken]
        public async Task<IActionResult> Register(RegisterUserViewModel user)
        {
            if (!ModelState.IsValid)
            {
                return View(user);
            }

            if (user == null)
            {
                return BadRequest();
            }

            try
            {
                await tokenAccessor.SetAuthorizationHeaderAsync(httpClient, true);
            }
            catch (Exception)
            {
                return Unauthorized();
            }

            var avatarUrl = "/images/default-profile-picture.png";
            if (user.Avatar != null && user.Avatar.Length > 0)
            {
                avatarUrl = "/" + await fileService.SaveFileAsync(user.Avatar);
            }

            var newUser = new CreateUserModel();
            newUser.Attributes.Add("avatar", avatarUrl);
            newUser.Email = user.Email;
            newUser.Username = user.Email;
            newUser.Credentials.Add(new UserCredentials { Value = user.Password });

            var requestUri = $"{options.Value.Host}/admin/realms/{options.Value.Realm}/users";

            var serializerOptions = new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            };
            var userData = JsonSerializer.Serialize(newUser, serializerOptions);

            HttpContent content = new StringContent(userData, Encoding.UTF8, "application/json");

            var response = await httpClient.PostAsync(requestUri, content);

            if (response.IsSuccessStatusCode)
            {
                return Redirect(Url.Action("Index", "Home"));
            }

            var errorBody = await response.Content.ReadAsStringAsync();
            return BadRequest($"Keycloak error {response.StatusCode}: {errorBody}");
        }

        [HttpGet]
        public async Task Login(string? returnUrl = null)
        {
            await HttpContext.ChallengeAsync("keycloak", new AuthenticationProperties
            {
                RedirectUri = returnUrl ?? Url.Action("Index", "Home")
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignOutAsync("keycloak", new AuthenticationProperties
            {
                RedirectUri = Url.Action("Index", "Home")
            });
        }
    }

    internal class CreateUserModel
    {
        public Dictionary<string, string> Attributes { get; set; } = new();
        public string Username { get; set; }
        public string Email { get; set; }
        public bool Enabled { get; set; } = true;
        public bool EmailVerified { get; set; } = true;
        public List<UserCredentials> Credentials { get; set; } = new();
    }

    internal class UserCredentials
    {
        public string Type { get; set; } = "password";
        public bool Temporary { get; set; } = false;
        public string Value { get; set; }
    }
}