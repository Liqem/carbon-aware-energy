using CarbonAware.Infrastructure.Ingestion;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CarbonAware.Functions.Tests;

public class StartupTests
{
    private static IConfiguration Config(params (string Key, string? Value)[] values) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(values.ToDictionary(v => v.Key, v => v.Value))
            .Build();

    [Fact]
    public void Missing_connection_string_fails_at_startup_with_a_message_that_says_what_to_set()
    {
        var error = Assert.Throws<InvalidOperationException>(() => Startup.ConfigureServices(new ServiceCollection(), Config()));

        Assert.Contains("ConnectionStrings__Sql", error.Message);
    }

    [Fact]
    public void With_a_connection_string_the_ingestion_runner_can_be_resolved()
    {
        var services = new ServiceCollection();
        Startup.ConfigureServices(services, Config(("ConnectionStrings:Sql", "Server=unused;Database=x")));
        using var provider = services.BuildServiceProvider(validateScopes: true);

        using var scope = provider.CreateScope();

        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IIngestionRunner>());
    }
}
