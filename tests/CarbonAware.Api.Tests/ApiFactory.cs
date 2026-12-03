using CarbonAware.Infrastructure.Neso;
using CarbonAware.TestSupport;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;

namespace CarbonAware.Api.Tests;

/// <summary>
/// Boots the real API in memory against a throwaway SQL Server database, with the clock and the
/// NESO client replaced by fakes. Everything between HTTP and SQL is the production code.
/// </summary>
public sealed class ApiFactory(SqlServerFixture db, string? ingestApiKey = "test-key", int? backgroundIntervalMinutes = null, string? webRoot = null)
    : WebApplicationFactory<Program>
{
    /// <summary>Fixed "now" so recommendations are deterministic.</summary>
    public FakeTimeProvider Clock { get; } = new(DateTimeOffset.Parse("2026-12-03T12:10:00Z"));

    /// <summary>Stands in for the real NESO API.</summary>
    public FakeNesoClient Neso { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Production, like the deployed app. In Development ASP.NET also reads a manifest of whatever was in the
        // project's real wwwroot at build time (the end-to-end build puts the Angular app there), so results
        // would depend on what was built on the machine.
        builder.UseEnvironment("Production");
        builder.UseSetting("ConnectionStrings:Sql", db.ConnectionString);
        if (ingestApiKey is not null)
        {
            builder.UseSetting("Ingestion:ApiKey", ingestApiKey);
        }

        if (backgroundIntervalMinutes is not null)
        {
            builder.UseSetting("Ingestion:BackgroundIntervalMinutes", backgroundIntervalMinutes.Value.ToString());
        }

        if (webRoot is not null)
        {
            builder.UseWebRoot(webRoot);
        }

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Clock);
            services.RemoveAll<INesoClient>();
            services.AddSingleton<INesoClient>(Neso);
        });
    }
}
