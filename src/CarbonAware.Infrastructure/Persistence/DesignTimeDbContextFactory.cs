using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace CarbonAware.Infrastructure.Persistence;

/// <summary>
/// Lets <c>dotnet ef</c> build the context when generating migrations, without needing a host project.
/// The connection string comes from the environment, so no credentials live in the repo.
/// </summary>
internal sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<CarbonDbContext>
{
    public CarbonDbContext CreateDbContext(string[] args)
    {
        var connection = Environment.GetEnvironmentVariable("CARBONAWARE_SQL")
            ?? @"Server=localhost\SQLEXPRESS;Database=CarbonAware;Trusted_Connection=True;TrustServerCertificate=True";

        return new CarbonDbContext(new DbContextOptionsBuilder<CarbonDbContext>().UseSqlServer(connection).Options);
    }
}
