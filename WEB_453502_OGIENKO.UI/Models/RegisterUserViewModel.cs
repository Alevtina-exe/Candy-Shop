using System.ComponentModel.DataAnnotations;

namespace WEB_453502_OGIENKO.UI.Models
{
    public class RegisterUserViewModel
    {
        [Required]
        [StringLength(100, MinimumLength = 3)]
        public string UserName { get; set; } = string.Empty;
        [Required, EmailAddress, StringLength(320)]
        public string Email { get; set; } = string.Empty;
        [Required, MinLength(12)]
        public string Password { get; set; } = string.Empty;
        [Required]
        [Compare(nameof(Password))]
        public string ConfirmPassword { get; set; } = string.Empty;
        [StringLength(200)]
        public string? DisplayName { get; set; }
    }
}
