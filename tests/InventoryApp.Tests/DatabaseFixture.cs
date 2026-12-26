using InventoryApp.Api.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace InventoryApp.Tests;

// Creates a temporary PostgreSQL database for the tests and drops it at the end
public class DatabaseFixture : IAsyncLifetime
{
    private readonly string _connectionString = new NpgsqlConnectionStringBuilder(
        Environment.GetEnvironmentVariable("TEST_DB")
        ?? "Host=localhost;Port=5432;Username=postgres;Password=postgres")
    {
        Database = $"inventory_tests_{Guid.NewGuid():N}"
    }.ConnectionString;

    public AppDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(_connectionString).Options);

    public async Task InitializeAsync()
    {
        await using var db = CreateContext();
        await db.Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        await using var db = CreateContext();
        await db.Database.EnsureDeletedAsync();
    }
}
