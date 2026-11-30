using System.ComponentModel.DataAnnotations;
using FluentAssertions;
using WEB_453502_OGIENKO.UI.Models;

namespace WEB_453502_OGIENKO.Tests.UnitUI.Models;

public class RegisterUserViewModelTests
{
    private static List<ValidationResult> Validate(object model)
    {
        var ctx = new ValidationContext(model);
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, ctx, results, validateAllProperties: true);
        return results;
    }

    [Fact]
    public void AllFieldsValid_NoErrors()
    {
        var model = new RegisterUserViewModel
        {
            Email = "a@b.c",
            Password = "p1",
            ConfirmPassword = "p1"
        };

        Validate(model).Should().BeEmpty();
    }

    [Theory]
    [InlineData("", "p", "p")]
    [InlineData("a@b.c", "", "p")]
    [InlineData("a@b.c", "p", "")]
    public void RequiredFields_Missing_ProducesErrors(string email, string password, string confirm)
    {
        var model = new RegisterUserViewModel
        {
            Email = email,
            Password = password,
            ConfirmPassword = confirm
        };

        Validate(model).Should().NotBeEmpty();
    }

    [Fact]
    public void PasswordsDiffer_ProducesCompareError()
    {
        var model = new RegisterUserViewModel
        {
            Email = "a@b.c",
            Password = "one",
            ConfirmPassword = "two"
        };

        var errors = Validate(model);

        errors.Should().Contain(e =>
            e.MemberNames.Contains(nameof(RegisterUserViewModel.ConfirmPassword)));
    }
}