using FluentAssertions;
using Microsoft.AspNetCore.Http;
using NSubstitute;
using WEB_453502_OGIENKO.API.Use_Cases;
using WEB_453502_OGIENKO.Domain.Entities;
using WEB_453502_OGIENKO.Tests.Helpers;

namespace WEB_453502_OGIENKO.Tests.Unit.UseCases
{
    public class NSubstituteGetListOfProductsTests
    {
        private static GetListOfProductsHandler CreateHandler(API.Data.AppDbContext ctx)
        {
            var httpContextAccessor = Substitute.For<IHttpContextAccessor>();

            httpContextAccessor.HttpContext.Returns((HttpContext)null);

            return new GetListOfProductsHandler(ctx, httpContextAccessor);
        }

        private static async Task SeedAsync(API.Data.AppDbContext ctx)
        {
            ctx.Categories.AddRange(
                new GummiCategory { Name = "Sweet", NormalizedName = "sweet" },
                new GummiCategory { Name = "Sour", NormalizedName = "sour" });

            for (int i = 1; i <= 10; i++)
            {
                ctx.Candies.Add(new GummiCandy
                {
                    Name = $"C{i}",
                    Description = "d",
                    Price = i,
                    CategoryId = (i % 2) + 1
                });
            }
            await ctx.SaveChangesAsync();
        }

        [Fact]
        public async Task Handle_Default_ReturnsFirstPageOfThreeItems()
        {
            var ctx = TestDbContextFactory.CreateSqliteInMemory(out var conn);
            await SeedAsync(ctx);
            var handler = CreateHandler(ctx);

            var result = await handler.Handle(new GetListOfProducts(null), CancellationToken.None);

            result.Successfull.Should().BeTrue();
            result.Data!.CurrentPage.Should().Be(1);
            result.Data.Items.Count.Should().Be(3);
            result.Data.TotalPages.Should().Be(4);
            result.Data.Items[0].Should().BeEquivalentTo(ctx.Candies.First());
        }

        [Fact]
        public async Task Handle_SpecifiedPage_ReturnsCorrectPage()
        {
            var ctx = TestDbContextFactory.CreateSqliteInMemory(out var conn);
            await SeedAsync(ctx);
            var handler = CreateHandler(ctx);

            var result = await handler.Handle(new GetListOfProducts(null, 2, 3), CancellationToken.None);

            result.Data!.CurrentPage.Should().Be(2);
            result.Data.Items.Count.Should().Be(3);
            result.Data.Items[0].Name.Should().Be("C4");
        }

        [Fact]
        public async Task Handle_FilterByCategory_ReturnsOnlyMatchingItems()
        {
            var ctx = TestDbContextFactory.CreateSqliteInMemory(out var conn);
            await SeedAsync(ctx);
            var handler = CreateHandler(ctx);

            var result = await handler.Handle(new GetListOfProducts("sweet", 1, 10), CancellationToken.None);

            result.Data!.Items.Should().OnlyContain(c => c.CategoryId == 1);
        }

        [Fact]
        public async Task Handle_PageSizeExceedsMax_ClampsToMax()
        {
            var ctx = TestDbContextFactory.CreateSqliteInMemory(out var conn);
            await SeedAsync(ctx);
            var handler = CreateHandler(ctx);

            var result = await handler.Handle(new GetListOfProducts(null, 1, 50), CancellationToken.None);

            result.Data!.Items.Count.Should().BeLessThanOrEqualTo(20);
        }

        [Fact]
        public async Task Handle_PageExceedsTotalPages_ReturnsError()
        {
            var ctx = TestDbContextFactory.CreateSqliteInMemory(out var conn);
            await SeedAsync(ctx);
            var handler = CreateHandler(ctx);

            var result = await handler.Handle(new GetListOfProducts(null, 999, 3), CancellationToken.None);

            result.Successfull.Should().BeFalse();
        }
    }
}