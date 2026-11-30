using FluentAssertions;
using WEB_453502_OGIENKO.Domain.Models;

namespace WEB_453502_OGIENKO.Tests.Unit.Domain;

public class ResponseDataTests
{
    [Fact]
    public void Success_SetsDataAndSuccessfulFlag()
    {
        // Act
        var result = ResponseData<int>.Success(42);

        // Assert
        result.Data.Should().Be(42);
        result.Successfull.Should().BeTrue();
        result.ErrorMessage.Should().BeNull();
    }

    [Fact]
    public void Error_SetsErrorMessageAndSuccessfulFalse()
    {
        // Act
        var result = ResponseData<int>.Error("boom");

        // Assert
        result.Successfull.Should().BeFalse();
        result.ErrorMessage.Should().Be("boom");
        result.Data.Should().Be(default);
    }

    [Fact]
    public void Error_WithData_KeepsData()
    {
        // Act
        var result = ResponseData<string>.Error("msg", "payload");

        // Assert
        result.Data.Should().Be("payload");
        result.Successfull.Should().BeFalse();
    }

    [Fact]
    public void Success_DefaultSuccessfulIsTrue()
    {
        // Act
        var data = new ResponseData<object>();
        // Assert
        data.Successfull.Should().BeTrue();
        data.ErrorMessage.Should().BeNull();
    }
}