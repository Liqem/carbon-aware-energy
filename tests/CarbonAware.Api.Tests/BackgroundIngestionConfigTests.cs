using CarbonAware.Infrastructure.Ingestion;
using CarbonAware.TestSupport;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace CarbonAware.Api.Tests;

public class BackgroundIngestionConfigTests : IClassFixture<SqlServerFixture>
{
    private readonly SqlServerFixture _db;

    public BackgroundIngestionConfigTests(SqlServerFixture db) => _db = db;

    [Fact]
    public void IsOffByDefault()
    {
        using var factory = new ApiFactory(_db);

        Assert.DoesNotContain(factory.Services.GetServices<IHostedService>(), s => s is IngestionBackgroundService);
    }

    [Fact]
    public void IsOnWhenAnIntervalIsConfigured()
    {
        using var factory = new ApiFactory(_db, backgroundIntervalMinutes: 15);

        Assert.Contains(factory.Services.GetServices<IHostedService>(), s => s is IngestionBackgroundService);
    }
}
