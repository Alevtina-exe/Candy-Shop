using FluentAssertions;
using WEB_453502_OGIENKO.Domain.Entities;
using WEB_453502_OGIENKO.Tests.Helpers;

namespace WEB_453502_OGIENKO.Tests.Integration;

public class AppDbContextTests
{
    [Fact]
    public async Task CanAddAndRetrieveCandy()
    {
        var ctx = TestDbContextFactory.CreateSqliteInMemory(out var conn);

        ctx.Candies.Add(new GummiCandy
        {
            Name = "Bears",
            Description = "Classic",
            Price = 5.5,
            CategoryId = 1
        });
        await ctx.SaveChangesAsync();

        var loaded = ctx.Candies.Single();
        loaded.Name.Should().Be("Bears");
        loaded.Price.Should().Be(5.5);

        ctx.Dispose(); conn.Dispose();
    }

    [Fact]
    public async Task CascadeConsistency_NoOrphanCandiesIsNotEnforced()
    {
        // В модели нет явных FK — проверяем, что запись с несуществующей категорией сохраняется
        // Это фиксирует текущее поведение схемы.
        var ctx = TestDbContextFactory.CreateSqliteInMemory(out var conn);

        ctx.Candies.Add(new GummiCandy { Name = "X", Description = "d", Price = 1, CategoryId = 999 });
        await ctx.SaveChangesAsync();

        ctx.Candies.Count().Should().Be(1);

        ctx.Dispose(); conn.Dispose();
    }

    [Fact]
    public async Task ExecuteDelete_RemovesWithoutTracking()
    {
        var ctx = TestDbContextFactory.CreateSqliteInMemory(out var conn);
        ctx.Candies.AddRange(
            new GummiCandy { Name = "A", Description = "d", Price = 1, CategoryId = 1 },
            new GummiCandy { Name = "B", Description = "d", Price = 2, CategoryId = 1 });
        await ctx.SaveChangesAsync();

        var affected = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions
            .ExecuteDeleteAsync(ctx.Candies.Where(c => c.Name == "A"));

        affected.Should().Be(1);
        ctx.Candies.Count().Should().Be(1);

        ctx.Dispose(); conn.Dispose();
    }
}