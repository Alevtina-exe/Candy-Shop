using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.DependencyInjection;
using WEB_453502_OGIENKO.API.Features;
using WEB_453502_OGIENKO.API.Use_Cases;
using WEB_453502_OGIENKO.Domain.Entities;
using WEB_453502_OGIENKO.Domain.Models;
using WEB_453502_OGIENKO.Tests.Helpers;

namespace WEB_453502_OGIENKO.Tests.Unit.Features;

public class UpdateGummiCandyTests
{
    private static IMediator CreateMediator(API.Data.AppDbContext ctx, IWebHostEnvironment env)
    {
        var services = new ServiceCollection();
        services.AddSingleton(ctx);
        services.AddLogging();
        services.AddSingleton(env);
        services.AddSingleton<IHttpContextAccessor>(new HttpContextAccessor());
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssemblyContaining<UpdateProduct>());
        return services.BuildServiceProvider().GetRequiredService<IMediator>();
    }

    [Fact]
    public async Task Handler_MissingId_ReturnsNotFound()
    {
        var ctx = TestDbContextFactory.CreateSqliteInMemory(out var conn);
        using var env = new TestWebHostEnvironment();
        var mediator = CreateMediator(ctx, env);
        var dto = new UpdateGummiCandy.RequestDTO("N", "D", 1.0, 1);

        var result = await UpdateGummiCandy.Handler(42, dto, null, mediator);

        result.Should().BeOfType<NotFound<ResponseData<GummiCandy>>>();
        ctx.Dispose(); conn.Dispose();
    }

    [Fact]
    public async Task Handler_ExistingWithoutFile_UpdatesFieldsButKeepsImage()
    {
        var ctx = TestDbContextFactory.CreateSqliteInMemory(out var conn);
        using var env = new TestWebHostEnvironment();
        var mediator = CreateMediator(ctx, env);
        var candy = new GummiCandy { Name = "Old", Description = "Old", Price = 1, CategoryId = 1, Image = "Images/old.jpg" };
        ctx.Candies.Add(candy);
        await ctx.SaveChangesAsync();

        var dto = new UpdateGummiCandy.RequestDTO("New", "New desc", 99.9, 5);
        var result = await UpdateGummiCandy.Handler(candy.Id, dto, null, mediator);

        result.Should().BeOfType<Ok<ResponseData<GummiCandy>>>();
        var updated = ((Ok<ResponseData<GummiCandy>>)result).Value!.Data!;
        updated.Name.Should().Be("New");
        updated.Description.Should().Be("New desc");
        updated.Price.Should().Be(99.9);
        updated.CategoryId.Should().Be(5);
        updated.Image.Should().Be("Images/old.jpg");
        ctx.Dispose(); conn.Dispose();
    }

    [Fact]
    public async Task Handler_WithFile_ReplacesImage()
    {
        var ctx = TestDbContextFactory.CreateSqliteInMemory(out var conn);
        using var env = new TestWebHostEnvironment();
        var mediator = CreateMediator(ctx, env);
        var candy = new GummiCandy { Name = "A", Description = "A", Price = 1, CategoryId = 1, Image = "Images/old.jpg" };
        ctx.Candies.Add(candy);
        await ctx.SaveChangesAsync();

        var dto = new UpdateGummiCandy.RequestDTO("A", "A", 1, 1);
        var file = TestFormFile.Create("new.png");

        var result = await UpdateGummiCandy.Handler(candy.Id, dto, file, mediator);

        var updated = ((Ok<ResponseData<GummiCandy>>)result).Value!.Data!;
        updated.Image.Should().StartWith("Images/").And.EndWith(".png");
        updated.Image.Should().NotBe("Images/old.jpg");
        ctx.Dispose(); conn.Dispose();
    }

    [Fact]
    public async Task Handler_EmptyFile_KeepsExistingImage()
    {
        var ctx = TestDbContextFactory.CreateSqliteInMemory(out var conn);
        using var env = new TestWebHostEnvironment();
        var mediator = CreateMediator(ctx, env);
        var candy = new GummiCandy { Name = "A", Description = "A", Price = 1, CategoryId = 1, Image = "Images/keep.jpg" };
        ctx.Candies.Add(candy);
        await ctx.SaveChangesAsync();

        var dto = new UpdateGummiCandy.RequestDTO("A", "A", 1, 1);
        var file = TestFormFile.Create("empty.jpg", "");

        var result = await UpdateGummiCandy.Handler(candy.Id, dto, file, mediator);

        ((Ok<ResponseData<GummiCandy>>)result).Value!.Data!.Image.Should().Be("Images/keep.jpg");
        ctx.Dispose(); conn.Dispose();
    }

    [Fact]
    public async Task Handler_NegativePrice_StillPersists()
    {
        var ctx = TestDbContextFactory.CreateSqliteInMemory(out var conn);
        using var env = new TestWebHostEnvironment();
        var mediator = CreateMediator(ctx, env);
        var candy = new GummiCandy { Name = "A", Description = "A", Price = 5, CategoryId = 1 };
        ctx.Candies.Add(candy);
        await ctx.SaveChangesAsync();

        var dto = new UpdateGummiCandy.RequestDTO("A", "A", -1, 1);
        var result = await UpdateGummiCandy.Handler(candy.Id, dto, null, mediator);

        result.Should().BeOfType<Ok<ResponseData<GummiCandy>>>();
        ((Ok<ResponseData<GummiCandy>>)result).Value!.Data!.Price.Should().Be(-1);
        ctx.Dispose(); conn.Dispose();
    }
}