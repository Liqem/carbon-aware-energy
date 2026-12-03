using CarbonAware.Infrastructure.Ingestion;
using CarbonAware.Infrastructure.Neso;
using CarbonAware.Infrastructure.Persistence;
using CarbonAware.Infrastructure.Reading;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CarbonAware.Infrastructure;

/// <summary>Registers everything the infrastructure project provides.</summary>
public static class ServiceCollectionExtensions
{
    /// <summary>Adds the database, NESO client, ingestion and read services.</summary>
    /// <param name="services">The service collection.</param>
    /// <param name="connectionString">SQL Server connection string. Never hard-coded: supplied by configuration.</param>
    /// <param name="nesoBaseAddress">Override for tests. Defaults to the public NESO API.</param>
    public static IServiceCollection AddCarbonAwareInfrastructure(
        this IServiceCollection services, string connectionString, Uri? nesoBaseAddress = null)
    {
        // Retry on failure because Azure SQL serverless can pause itself and take a moment to wake.
        services.AddDbContext<CarbonDbContext>(o => o.UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure()));
        services.AddHttpClient<INesoClient, NesoClient>(c =>
        {
            c.BaseAddress = nesoBaseAddress ?? new Uri("https://api.carbonintensity.org.uk/");
            c.Timeout = TimeSpan.FromSeconds(30);
        });
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<IngestionService>();
        services.AddScoped<IIngestionRunner>(sp => sp.GetRequiredService<IngestionService>());
        services.AddScoped<AccuracyReader>();
        services.AddScoped<ForecastReader>();
        return services;
    }
}
