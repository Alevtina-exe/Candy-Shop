using Microsoft.EntityFrameworkCore;
using WEB_453502_OGIENKO.Domain.Entities;

namespace WEB_453502_OGIENKO.API.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options)
        {
        }

        public DbSet<GummiCandy> Candies { get; set; }
        public DbSet<GummiCategory> Categories { get; set; }
    }
}