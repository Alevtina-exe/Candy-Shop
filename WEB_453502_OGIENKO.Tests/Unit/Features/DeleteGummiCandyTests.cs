using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Moq;
using WEB_453502_OGIENKO.API.Features;
using WEB_453502_OGIENKO.Domain.Entities;
using WEB_453502_OGIENKO.Domain.Models;
using WEB_453502_OGIENKO.Tests.Helpers;

namespace WEB_453502_OGIENKO.Tests.Unit.Features;

public class DeleteGummiCandyTests
{
    [Fact]
    public async Task Handler_ExistingId_ReturnsOkTrue()
    {
        var ctx = TestDbContextFactory.CreateSqliteInMemory(out var conn);
        var candy = new GummiCandy { Name = "A", Description = "d", Price = 1, CategoryId = 1 };
        ctx.Candies.Add(candy);
        await ctx.SaveChangesAsync();

        var result = await DeleteGummiCandy.Handler(candy.Id, ctx, Mock.Of<IWebHostEnvironment>());

        result.Should().BeOfType<Ok<ResponseData<bool>>>();
        ((Ok<ResponseData<bool>>)result).Value!.Data.Should().BeTrue();
        (await ctx.Candies.CountAsync()).Should().Be(0);
        ctx.Dispose(); conn.Dispose();
    }

    [Fact]
    public async Task Handler_MissingId_ReturnsNotFound()
    {
        var ctx = TestDbContextFactory.CreateSqliteInMemory(out var conn);

        var result = await DeleteGummiCandy.Handler(404, ctx, Mock.Of<IWebHostEnvironment>());

        result.Should().BeOfType<NotFound<ResponseData<bool>>>();
        ((NotFound<ResponseData<bool>>)result).Value!.Successfull.Should().BeFalse();
        ctx.Dispose(); conn.Dispose();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(int.MaxValue)]
    public async Task Handler_InvalidBoundaryIds_ReturnNotFound(int id)
    {
        var ctx = TestDbContextFactory.CreateSqliteInMemory(out var conn);

        var result = await DeleteGummiCandy.Handler(id, ctx, Mock.Of<IWebHostEnvironment>());

        result.Should().BeOfType<NotFound<ResponseData<bool>>>();
        ctx.Dispose(); conn.Dispose();
    }
}