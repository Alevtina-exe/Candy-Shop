using System.ComponentModel.DataAnnotations;

namespace WEB_453502_OGIENKO.UI.Models;

public sealed class LoginViewModel
{
    [Required]
    public string UserNameOrEmail { get; set; } = string.Empty;
    [Required]
    public string Password { get; set; } = string.Empty;
    public bool RememberMe { get; set; }
    public string? ReturnUrl { get; set; }
}
