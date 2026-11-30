using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using WEB_453502_OGIENKO.API.Data;

namespace WEB_453502_OGIENKO.Tests.Helpers;

public static class TestDbContextFactory
{
    public static AppDbContext CreateSqliteInMemory(out SqliteConnection connection)
    {
        connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;

        var context = new AppDbContext(options);
        context.Database.EnsureCreated();
        return context;
    }

    public static AppDbContext CreateSqliteInMemory() => CreateSqliteInMemory(out _);
}