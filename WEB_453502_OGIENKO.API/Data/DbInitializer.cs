using Microsoft.EntityFrameworkCore;
using WEB_453502_OGIENKO.Domain.Entities;

namespace WEB_453502_OGIENKO.API.Data
{
    public static class DbInitializer
    {
        public static async Task SeedData(WebApplication app)
        {
            using var scope = app.Services.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var baseUrl = app.Configuration["ApiUrl"] ?? "https://localhost:7002";

            await context.Database.MigrateAsync();

            if (!await context.Categories.AnyAsync())
            {
                var categories = new List<GummiCategory>
                {
                    new() { Name = "Сладкий мармелад", NormalizedName = "sweet" },
                    new() { Name = "Кислый мармелад", NormalizedName = "sour" },
                    new() { Name = "Мармелад в драже", NormalizedName = "coated-with-dragee" },
                    new() { Name = "Желейные бобы", NormalizedName = "jelly-beans" },
                    new() { Name = "Острый мармелад", NormalizedName = "spicy" },
                    new() { Name = "Мармеладные палочки", NormalizedName = "stix" },
                    new() { Name = "Мармеладные полоски", NormalizedName = "stripes" }
                };

                await context.Categories.AddRangeAsync(categories);
                await context.SaveChangesAsync();
            }

            if (!await context.Candies.AnyAsync())
            {
                var categories = await context.Categories.ToListAsync();

                var candies = new List<GummiCandy>
                {
                    new()
                    {
                        Name = "Мармелад жевательный Haribo Goldbears",
                        Description = "Классический сладкий мармелад в форме мишек",
                        Price = 5.50,
                        CategoryId = categories.FirstOrDefault(c => c.NormalizedName.Equals("sweet"))?.Id ?? 1,
                        Image = $"{baseUrl}/Images/haribo-goldbears.jpg"
                    },
                    new()
                    {
                        Name = "Мармелад жевательный БонПари Кислые Червячки",
                        Description = "Экстремально кислые фруктовые червячки",
                        Price = 3.20,
                        CategoryId = categories.FirstOrDefault(c => c.NormalizedName.Equals("sour"))?.Id ?? 1,
                        Image = $"{baseUrl}/Images/bonpari-sour-worms.jpg"
                    },
                    new()
                    {
                        Name = "Мармелад жевательный Fini Jelly Berries",
                        Description = "Мармелад в форме ягод в хрустящем драже",
                        Price = 6.00,
                        CategoryId = categories.FirstOrDefault(c => c.NormalizedName.Equals("coated-with-dragee"))?.Id ?? 1,
                        Image = $"{baseUrl}/Images/fini-jelly-berries.jpg"
                    },
                    new()
                    {
                        Name = "Желейные бобы Jelly Belly",
                        Description = "Разноцветные желейные бобы, 20 вкусов",
                        Price = 8.90,
                        CategoryId = categories.FirstOrDefault(c => c.NormalizedName.Equals("jelly-beans"))?.Id ?? 1,
                        Image = $"{baseUrl}/Images/jelly-belly.jpg"
                    },
                    new()
                    {
                        Name = "Мармелад жевательный острый Fini Перец чили",
                        Description = "Мармелад с добавлением экстракта чили",
                        Price = 61.50,
                        CategoryId = categories.FirstOrDefault(c => c.NormalizedName.Equals("spicy"))?.Id ?? 1,
                        Image = $"{baseUrl}/Images/fini-chili-pepper.jpg"
                    },
                    new()
                    {
                        Name = "Мармелад жевательный Haribo Balla Stixx со вкусом колы",
                        Description = "Мармеладные палочки со вкусом колы",
                        Price = 8.50,
                        CategoryId = categories.FirstOrDefault(c => c.NormalizedName.Equals("stix"))?.Id ?? 1,
                        Image = $"{baseUrl}/Images/haribo-balla-stixx-cola.jpg"
                    },
                    new()
                    {
                        Name = "Мармелад жевательный Chupa Chups Страйпсы со вкусом яблока",
                        Description = "Мармеладные полоски со вкусом яблока",
                        Price = 5.90,
                        CategoryId = categories.FirstOrDefault(c => c.NormalizedName.Equals("stripes"))?.Id ?? 1,
                        Image = $"{baseUrl}/Images/chupa-chups-apple-stripes.jpg"
                    }
                };

                await context.Candies.AddRangeAsync(candies);
                await context.SaveChangesAsync();
            }
        }
    }
}