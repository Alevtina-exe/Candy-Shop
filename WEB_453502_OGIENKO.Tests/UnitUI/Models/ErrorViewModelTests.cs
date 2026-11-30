using FluentAssertions;
using WEB_453502_OGIENKO.UI.Models;

namespace WEB_453502_OGIENKO.Tests.UnitUI.Models;

public class ErrorViewModelTests
{
    [Theory]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("   ", true)] // пробелы — непустая строка
    [InlineData("abc", true)]
    public void ShowRequestId_ReflectsWhetherRequestIdIsNonEmpty(string? id, bool expected)
    {
        var model = new ErrorViewModel { RequestId = id };

        model.ShowRequestId.Should().Be(expected);
    }

    [Fact]
    public void ShowRequestId_DefaultModel_IsFalse()
    {
        new ErrorViewModel().ShowRequestId.Should().BeFalse();
    }
}