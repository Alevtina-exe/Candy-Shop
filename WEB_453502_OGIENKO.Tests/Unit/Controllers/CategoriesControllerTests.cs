using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using WEB_453502_OGIENKO.API.Controllers;
using WEB_453502_OGIENKO.API.Data;
using WEB_453502_OGIENKO.Domain.Entities;
using WEB_453502_OGIENKO.Tests.Helpers;

namespace WEB_453502_OGIENKO.Tests.Unit.Controllers;

public class CategoriesControllerTests
{
    private static (CategoriesController controller, AppDbContext ctx, SqliteConnection conn) Setup()
    {
        var ctx = TestDbContextFactory.CreateSqliteInMemory(out var conn);
        var controller = new CategoriesController(ctx);
        return (controller, ctx, conn);
    }
    [Fact]
    public async Task GetCategories_ReturnsAll()
    {
        var (controller, ctx, conn) = Setup();
        ctx.Categories.AddRange(
            new GummiCategory { Name = "Sweet", NormalizedName = "sweet" },
            new GummiCategory { Name = "Sour", NormalizedName = "sour" });
        await ctx.SaveChangesAsync();

        var result = await controller.GetCategories();

        result.Value.Should().NotBeNull();
        result.Value.Should().HaveCount(2);
        result.Value!.Select(c => c.Name).Should().BeEquivalentTo(new[] { "Sweet", "Sour" });

        ctx.Dispose(); conn.Dispose();
    }

    [Fact]
    public async Task GetCategories_EmptyDb_ReturnsEmptyList()
    {
        var (controller, ctx, conn) = Setup();

        var result = await controller.GetCategories();

        result.Value.Should().NotBeNull();
        result.Value.Should().BeEmpty();

        ctx.Dispose(); conn.Dispose();
    }

    [Fact]
    public async Task GetGummiCategory_ExistingId_ReturnsCategory()
    {
        var (controller, ctx, conn) = Setup();
        var cat = new GummiCategory { Name = "Sweet", NormalizedName = "sweet" };
        ctx.Categories.Add(cat);
        await ctx.SaveChangesAsync();

        var result = await controller.GetGummiCategory(cat.Id);

        result.Value.Should().NotBeNull();
        result.Value!.Name.Should().Be("Sweet");

        ctx.Dispose(); conn.Dispose();
    }

    [Fact]
    public async Task GetGummiCategory_MissingId_ReturnsNotFound()
    {
        var (controller, ctx, conn) = Setup();

        var result = await controller.GetGummiCategory(999);

        result.Result.Should().BeOfType<NotFoundResult>();

        ctx.Dispose(); conn.Dispose();
    }

    [Fact]
    public async Task PutGummiCategory_IdMismatch_ReturnsBadRequest()
    {
        var (controller, ctx, conn) = Setup();
        var model = new GummiCategory { Id = 2, Name = "X", NormalizedName = "x" };

        var result = await controller.PutGummiCategory(5, model);

        result.Should().BeOfType<BadRequestResult>();

        ctx.Dispose(); conn.Dispose();
    }

    [Fact]
    public async Task PutGummiCategory_ValidUpdate_ReturnsNoContent()
    {
        var (controller, ctx, conn) = Setup();
        var cat = new GummiCategory { Name = "Old", NormalizedName = "old" };
        ctx.Categories.Add(cat);
        await ctx.SaveChangesAsync();

        cat.Name = "New";
        var result = await controller.PutGummiCategory(cat.Id, cat);

        result.Should().BeOfType<NoContentResult>();
        var fromDb = await ctx.Categories.FindAsync(cat.Id);
        fromDb!.Name.Should().Be("New");

        ctx.Dispose(); conn.Dispose();
    }

    [Fact]
    public async Task PutGummiCategory_MissingId_ThrowsConcurrencyAndReturnsNotFound()
    {
        var (controller, ctx, conn) = Setup();
        var model = new GummiCategory { Id = 999, Name = "X", NormalizedName = "x" };

        var result = await controller.PutGummiCategory(999, model);

        result.Should().BeOfType<NotFoundResult>();

        ctx.Dispose(); conn.Dispose();
    }

    [Fact]
    public async Task PostGummiCategory_PersistsAndReturnsCreatedAtAction()
    {
        var (controller, ctx, conn) = Setup();
        var model = new GummiCategory { Name = "Sweet", NormalizedName = "sweet" };

        var result = await controller.PostGummiCategory(model);

        result.Result.Should().BeOfType<CreatedAtActionResult>();
        var created = (CreatedAtActionResult)result.Result!;
        created.ActionName.Should().Be("GetGummiCategory");
        ((GummiCategory)created.Value!).Id.Should().BeGreaterThan(0);
        (await ctx.Categories.CountAsync()).Should().Be(1);

        ctx.Dispose(); conn.Dispose();
    }

    [Fact]
    public async Task DeleteGummiCategory_Existing_ReturnsNoContentAndRemoves()
    {
        var (controller, ctx, conn) = Setup();
        var cat = new GummiCategory { Name = "Sweet", NormalizedName = "sweet" };
        ctx.Categories.Add(cat);
        await ctx.SaveChangesAsync();

        var result = await controller.DeleteGummiCategory(cat.Id);

        result.Should().BeOfType<NoContentResult>();
        (await ctx.Categories.CountAsync()).Should().Be(0);

        ctx.Dispose(); conn.Dispose();
    }

    [Fact]
    public async Task DeleteGummiCategory_Missing_ReturnsNotFound()
    {
        var (controller, ctx, conn) = Setup();

        var result = await controller.DeleteGummiCategory(123);

        result.Should().BeOfType<NotFoundResult>();

        ctx.Dispose(); conn.Dispose();
    }
}