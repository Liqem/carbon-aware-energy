using CarbonAware.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace CarbonAware.Infrastructure.Tests;

/// <summary>
/// Gives each test class its own throwaway SQL Server database, created through the real
/// migrations. Tests that touch the database use the same engine as production on purpose:
/// SQLite or in-memory providers would hide SQL Server specific behaviour (see ADR 0001).
/// </summary>
public sealed class SqlServerFixture : IAsyncLifetime
{
    private readonly string _databaseName = $"CarbonAwareTests_{Guid.NewGuid():N}";
    private string _connectionString = "";

    public async Task InitializeAsync()
    {
        // CARBONAWARE_TEST_SQL points at a server (no database). CI sets it to a service container.
        var server = Environment.GetEnvironmentVariable("CARBONAWARE_TEST_SQL")
            ?? @"Server=localhost\SQLEXPRESS;Trusted_Connection=True;TrustServerCertificate=True";
        _connectionString = new SqlConnectionStringBuilder(server) { InitialCatalog = _databaseName }.ConnectionString;

        await using var db = CreateContext();
        await db.Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        await using var db = CreateContext();
        await db.Database.EnsureDeletedAsync();
    }

    public CarbonDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<CarbonDbContext>().UseSqlServer(_connectionString).Options);
}
