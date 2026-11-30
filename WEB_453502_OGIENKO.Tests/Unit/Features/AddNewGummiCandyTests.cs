using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WEB_453502_OGIENKO.API.Features;
using WEB_453502_OGIENKO.API.Use_Cases;
using WEB_453502_OGIENKO.Domain.Entities;
using WEB_453502_OGIENKO.Domain.Models;
using WEB_453502_OGIENKO.Tests.Helpers;

namespace WEB_453502_OGIENKO.Tests.Unit.Features;

public class AddNewGummiCandyValidatorTests
{
    private readonly AddNewGummiCandy.RequestValidator _validator = new();

    [Theory]
    [InlineData("", "desc", 5.0, 1, false)]                // пустое имя
    [InlineData("   ", "desc", 5.0, 1, false)]             // пробелы
    [InlineData("name", "", 5.0, 1, false)]                // пустое описание
    [InlineData("name", "desc", 0, 1, false)]              // цена = 0
    [InlineData("name", "desc", -3.5, 1, false)]           // цена < 0
    [InlineData("name", "desc", 5.0, 0, false)]            // категория 0
    [InlineData("name", "desc", 5.0, -1, false)]           // категория < 0
    [InlineData("name", "desc", 5.0, 1, true)]             // валидный
    public void Validate_Parameterized(string name, string desc, double price, int catId, bool expected)
    {
        var dto = new AddNewGummiCandy.RequestDTO(name, desc, price, catId);

        var result = _validator.Validate(dto);

        result.IsValid.Should().Be(expected);
    }

    [Fact]
    public void Validate_NameTooLong_Fails()
    {
        var dto = new AddNewGummiCandy.RequestDTO(new string('a', 101), "d", 1.0, 1);

        var result = _validator.Validate(dto);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == nameof(dto.Name));
    }

    [Fact]
    public void Validate_NameAtMaxLength_Succeeds()
    {
        var dto = new AddNewGummiCandy.RequestDTO(new string('a', 100), "d", 1.0, 1);

        var result = _validator.Validate(dto);

        result.IsValid.Should().BeTrue();
    }
}

public class AddNewGummiCandyHandlerTests
{
    private static IMediator CreateMediator(API.Data.AppDbContext ctx, IWebHostEnvironment env)
    {
        var services = new ServiceCollection();
        services.AddSingleton(ctx);
        services.AddLogging();
        services.AddSingleton(env);
        services.AddSingleton<IHttpContextAccessor>(new HttpContextAccessor());
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssemblyContaining<AddProduct>());
        return services.BuildServiceProvider().GetRequiredService<IMediator>();
    }

    [Fact]
    public async Task Handler_InvalidRequest_ReturnsBadRequest()
    {
        var ctx = TestDbContextFactory.CreateSqliteInMemory(out var conn);
        using var env = new TestWebHostEnvironment();
        var mediator = CreateMediator(ctx, env);
        var validator = new AddNewGummiCandy.RequestValidator();
        var dto = new AddNewGummiCandy.RequestDTO("", "", 0, 0);

        var result = await AddNewGummiCandy.Handler(dto, null, mediator, validator);

        result.Should().BeOfType<BadRequest<ResponseData<GummiCandy>>>();
        ctx.Candies.Should().BeEmpty();
        ctx.Dispose(); conn.Dispose();
    }

    [Fact]
    public async Task Handler_NoFile_UsesDefaultImage()
    {
        var ctx = TestDbContextFactory.CreateSqliteInMemory(out var conn);
        using var env = new TestWebHostEnvironment();
        var mediator = CreateMediator(ctx, env);
        var validator = new AddNewGummiCandy.RequestValidator();
        var dto = new AddNewGummiCandy.RequestDTO("Candy", "Desc", 9.99, 1);

        var result = await AddNewGummiCandy.Handler(dto, null, mediator, validator);

        result.Should().BeOfType<Created<ResponseData<GummiCandy>>>();
        var candy = ((Created<ResponseData<GummiCandy>>)result).Value!.Data!;
        candy.Image.Should().Be("Images/noimage.jpg");
        (await ctx.Candies.CountAsync()).Should().Be(1);
        ctx.Dispose(); conn.Dispose();
    }

    [Fact]
    public async Task Handler_WithFile_SavesFileAndSetsImagePath()
    {
        var ctx = TestDbContextFactory.CreateSqliteInMemory(out var conn);
        using var env = new TestWebHostEnvironment();
        var mediator = CreateMediator(ctx, env);
        var validator = new AddNewGummiCandy.RequestValidator();
        var dto = new AddNewGummiCandy.RequestDTO("Candy", "Desc", 9.99, 1);
        var file = TestFormFile.Create("photo.png");

        var result = await AddNewGummiCandy.Handler(dto, file, mediator, validator);

        var candy = ((Created<ResponseData<GummiCandy>>)result).Value!.Data!;
        candy.Image.Should().StartWith("Images/").And.EndWith(".png");
        File.Exists(Path.Combine(env.WebRootPath, candy.Image!)).Should().BeTrue();
        ctx.Dispose(); conn.Dispose();
    }

    [Fact]
    public async Task Handler_EmptyFile_IgnoresItAndUsesDefault()
    {
        var ctx = TestDbContextFactory.CreateSqliteInMemory(out var conn);
        using var env = new TestWebHostEnvironment();
        var mediator = CreateMediator(ctx, env);
        var validator = new AddNewGummiCandy.RequestValidator();
        var dto = new AddNewGummiCandy.RequestDTO("Candy", "Desc", 9.99, 1);
        var emptyFile = TestFormFile.Create("empty.jpg", "");

        var result = await AddNewGummiCandy.Handler(dto, emptyFile, mediator, validator);

        var candy = ((Created<ResponseData<GummiCandy>>)result).Value!.Data!;
        candy.Image.Should().Be("Images/noimage.jpg");
        ctx.Dispose(); conn.Dispose();
    }

    [Fact]
    public async Task Handler_CreatesRecordWithCorrectFields()
    {
        var ctx = TestDbContextFactory.CreateSqliteInMemory(out var conn);
        using var env = new TestWebHostEnvironment();
        var mediator = CreateMediator(ctx, env);
        var validator = new AddNewGummiCandy.RequestValidator();
        var dto = new AddNewGummiCandy.RequestDTO("Name", "Desc", 3.5, 7);

        await AddNewGummiCandy.Handler(dto, null, mediator, validator);

        var saved = ctx.Candies.Single();
        saved.Name.Should().Be("Name");
        saved.Description.Should().Be("Desc");
        saved.Price.Should().Be(3.5);
        saved.CategoryId.Should().Be(7);
        ctx.Dispose(); conn.Dispose();
    }
}