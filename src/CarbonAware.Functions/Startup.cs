using CarbonAware.Infrastructure;
using CarbonAware.Infrastructure.Neso;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CarbonAware.Functions;

/// <summary>Wires up the services the scheduled function needs. Separate from <c>Program</c> so tests can call it.</summary>
public static class Startup
{
    /// <summary>
    /// Registers the same database, NESO client and ingestion service the API uses, so the scheduled job
    /// and the manual <c>POST /api/ingest</c> endpoint run exactly the same code.
    /// </summary>
    /// <exception cref="InvalidOperationException">No SQL connection string is configured.</exception>
    public static IServiceCollection ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
        // Comes from an app setting (ConnectionStrings__Sql). In Azure it uses the function's managed identity,
        // so it holds no password.
        var connectionString = configuration.GetConnectionString("Sql")
            ?? throw new InvalidOperationException("Set ConnectionStrings:Sql (the ConnectionStrings__Sql app setting).");

        return services.AddCarbonAwareInfrastructure(connectionString, NesoBaseAddress.From(configuration));
    }
}
