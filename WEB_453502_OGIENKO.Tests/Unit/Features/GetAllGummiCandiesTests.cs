using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using WEB_453502_OGIENKO.API.Features;
using WEB_453502_OGIENKO.API.Use_Cases;
using WEB_453502_OGIENKO.Domain.Entities;
using WEB_453502_OGIENKO.Domain.Models;
using WEB_453502_OGIENKO.Tests.Helpers;

namespace WEB_453502_OGIENKO.Tests.Unit.Features;

public class GetAllGummiCandiesTests
{
    private sealed class PassthroughHybridCache : HybridCache
    {
        public override ValueTask<T> GetOrCreateAsync<TState, T>(
            string key, TState state,
            Func<TState, CancellationToken, ValueTask<T>> factory,
            HybridCacheEntryOptions? options = null,
            IEnumerable<string>? tags = null,
            CancellationToken cancellationToken = default)
            => factory(state, cancellationToken);

        public override ValueTask SetAsync<T>(
            string key, T value,
            HybridCacheEntryOptions? options = null,
            IEnumerable<string>? tags = null,
            CancellationToken cancellationToken = default)
            => ValueTask.CompletedTask;

        public override ValueTask RemoveAsync(
            string key,
            CancellationToken cancellationToken = default)
            => ValueTask.CompletedTask;

        public override ValueTask RemoveByTagAsync(
            string tag,
            CancellationToken cancellationToken = default)
            => ValueTask.CompletedTask;
    }

    private static DefaultHttpContext MakeHttpContext(string host = "localhost:7002", string scheme = "https")
    {
        var http = new DefaultHttpContext();
        http.Request.Host = new HostString(host);
        http.Request.Scheme = scheme;
        return http;
    }

    private static (IMediator mediator, HybridCache cache) CreateDependencies(
        API.Data.AppDbContext ctx, HttpContext http)
    {
        var accessor = new Mock<IHttpContextAccessor>();
        accessor.SetupGet(a => a.HttpContext).Returns(http);

        var services = new ServiceCollection();
        services.AddSingleton(ctx);
        services.AddLogging();
        services.AddSingleton(accessor.Object);
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssemblyContaining<GetListOfProducts>());
        var mediator = services.BuildServiceProvider().GetRequiredService<IMediator>();

        return (mediator, new PassthroughHybridCache());
    }

    private static async Task SeedAsync(API.Data.AppDbContext ctx)
    {
        ctx.Categories.AddRange(
            new GummiCategory { Name = "Sweet", NormalizedName = "sweet" },
            new GummiCategory { Name = "Sour", NormalizedName = "sour" });

        ctx.Candies.AddRange(
            new GummiCandy { Name = "C1", Description = "d", Price = 1, CategoryId = 1, Image = "Images/a.jpg" },
            new GummiCandy { Name = "C2", Description = "d", Price = 2, CategoryId = 1, Image = "https://cdn/x.jpg" },
            new GummiCandy { Name = "C3", Description = "d", Price = 3, CategoryId = 2, Image = null },
            new GummiCandy { Name = "C4", Description = "d", Price = 4, CategoryId = 2, Image = "Images/b.jpg" });
        await ctx.SaveChangesAsync();
    }

    [Fact]
    public async Task Handler_NoFilter_ReturnsPagedResult()
    {
        var ctx = TestDbContextFactory.CreateSqliteInMemory(out var conn);
        await SeedAsync(ctx);
        var (mediator, cache) = CreateDependencies(ctx, MakeHttpContext());

        var result = await GetAllGummiCandies.Handler(null, mediator, cache, pageNo: 1, pageSize: 3);

        result.Should().BeOfType<Ok<ResponseData<ListModel<GummiCandy>>>>();
        var model = ((Ok<ResponseData<ListModel<GummiCandy>>>)result).Value!.Data!;
        model.Items.Should().HaveCount(3);
        model.TotalPages.Should().Be(2);
        model.CurrentPage.Should().Be(1);
        ctx.Dispose(); conn.Dispose();
    }

    [Fact]
    public async Task Handler_SecondPage_ReturnsRemaining()
    {
        var ctx = TestDbContextFactory.CreateSqliteInMemory(out var conn);
        await SeedAsync(ctx);
        var (mediator, cache) = CreateDependencies(ctx, MakeHttpContext());

        var result = await GetAllGummiCandies.Handler(null, mediator, cache, pageNo: 2, pageSize: 3);

        var model = ((Ok<ResponseData<ListModel<GummiCandy>>>)result).Value!.Data!;
        model.Items.Should().HaveCount(1);
        model.CurrentPage.Should().Be(2);
        ctx.Dispose(); conn.Dispose();
    }

    [Fact]
    public async Task Handler_FilterByCategory_ReturnsOnlyMatching()
    {
        var ctx = TestDbContextFactory.CreateSqliteInMemory(out var conn);
        await SeedAsync(ctx);
        var (mediator, cache) = CreateDependencies(ctx, MakeHttpContext());

        var result = await GetAllGummiCandies.Handler("sweet", mediator, cache, 1, 10);

        var model = ((Ok<ResponseData<ListModel<GummiCandy>>>)result).Value!.Data!;
        model.Items.Should().HaveCount(2).And.OnlyContain(c => c.CategoryId == 1);
        ctx.Dispose(); conn.Dispose();
    }

    [Fact]
    public async Task Handler_UnknownCategory_ReturnsEmpty()
    {
        var ctx = TestDbContextFactory.CreateSqliteInMemory(out var conn);
        await SeedAsync(ctx);
        var (mediator, cache) = CreateDependencies(ctx, MakeHttpContext());

        var result = await GetAllGummiCandies.Handler("nope", mediator, cache, 1, 10);

        var model = ((Ok<ResponseData<ListModel<GummiCandy>>>)result).Value!.Data!;
        model.Items.Should().BeEmpty();
        ctx.Dispose(); conn.Dispose();
    }

    [Fact]
    public async Task Handler_NullImage_ReplacedWithDefault()
    {
        var ctx = TestDbContextFactory.CreateSqliteInMemory(out var conn);
        await SeedAsync(ctx);
        var (mediator, cache) = CreateDependencies(ctx, MakeHttpContext());

        var result = await GetAllGummiCandies.Handler(null, mediator, cache, 1, 10);

        var c3 = ((Ok<ResponseData<ListModel<GummiCandy>>>)result).Value!.Data!.Items.Single(c => c.Name == "C3");
        c3.Image.Should().Be("https://localhost:7002/Images/noimage.jpg");
        ctx.Dispose(); conn.Dispose();
    }

    [Fact]
    public async Task Handler_RelativeImage_BecomesAbsolute()
    {
        var ctx = TestDbContextFactory.CreateSqliteInMemory(out var conn);
        await SeedAsync(ctx);
        var (mediator, cache) = CreateDependencies(ctx, MakeHttpContext());

        var result = await GetAllGummiCandies.Handler(null, mediator, cache, 1, 10);

        var c1 = ((Ok<ResponseData<ListModel<GummiCandy>>>)result).Value!.Data!.Items.Single(c => c.Name == "C1");
        c1.Image.Should().Be("https://localhost:7002/Images/a.jpg");
        ctx.Dispose(); conn.Dispose();
    }

    [Fact]
    public async Task Handler_AbsoluteImage_LeftUntouched()
    {
        var ctx = TestDbContextFactory.CreateSqliteInMemory(out var conn);
        await SeedAsync(ctx);
        var (mediator, cache) = CreateDependencies(ctx, MakeHttpContext());

        var result = await GetAllGummiCandies.Handler(null, mediator, cache, 1, 10);

        var c2 = ((Ok<ResponseData<ListModel<GummiCandy>>>)result).Value!.Data!.Items.Single(c => c.Name == "C2");
        c2.Image.Should().Be("https://cdn/x.jpg");
        ctx.Dispose(); conn.Dispose();
    }
}