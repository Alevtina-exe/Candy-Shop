using FluentAssertions;
using Microsoft.AspNetCore.Http.HttpResults;
using WEB_453502_OGIENKO.API.Features;
using WEB_453502_OGIENKO.Domain.Entities;
using WEB_453502_OGIENKO.Domain.Models;
using WEB_453502_OGIENKO.Tests.Helpers;

namespace WEB_453502_OGIENKO.Tests.Unit.Features;

public class GetGummiCandyByIdTests
{
    [Fact]
    public async Task Handler_ExistingId_ReturnsOk()
    {
        var ctx = TestDbContextFactory.CreateSqliteInMemory(out var conn);
        var candy = new GummiCandy { Name = "X", Description = "d", Price = 9, CategoryId = 1 };
        ctx.Candies.Add(candy);
        await ctx.SaveChangesAsync();

        var result = await GetGummiCandyById.Handler(candy.Id, ctx);

        result.Should().BeOfType<Ok<ResponseData<GummiCandy>>>();
        var data = ((Ok<ResponseData<GummiCandy>>)result).Value!.Data!;
        data.Name.Should().Be("X");
        data.Price.Should().Be(9);

        ctx.Dispose(); conn.Dispose();
    }

    [Fact]
    public async Task Handler_MissingId_ReturnsNotFound()
    {
        var ctx = TestDbContextFactory.CreateSqliteInMemory(out var conn);

        var result = await GetGummiCandyById.Handler(999, ctx);

        result.Should().BeOfType<NotFound<ResponseData<GummiCandy>>>();
        ((NotFound<ResponseData<GummiCandy>>)result).Value!.Successfull.Should().BeFalse();

        ctx.Dispose(); conn.Dispose();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(int.MaxValue)]
    public async Task Handler_BoundaryIds_ReturnNotFound(int id)
    {
        var ctx = TestDbContextFactory.CreateSqliteInMemory(out var conn);

        var result = await GetGummiCandyById.Handler(id, ctx);

        result.Should().BeOfType<NotFound<ResponseData<GummiCandy>>>();

        ctx.Dispose(); conn.Dispose();
    }
}