using CarbonAware.Infrastructure.Neso;
using Microsoft.Extensions.Configuration;

namespace CarbonAware.Api.Tests;

/// <summary>The NESO address is a setting so end-to-end tests can point the API at a local stub.</summary>
public class NesoBaseUrlConfigTests
{
    [Fact]
    public void Defaults_to_the_public_NESO_API_when_nothing_is_configured()
    {
        Assert.Equal(new Uri("https://api.carbonintensity.org.uk/"), NesoBaseAddress.From(new ConfigurationBuilder().Build()));
    }

    [Fact]
    public void Uses_the_configured_address()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Neso:BaseUrl"] = "http://localhost:5555" })
            .Build();

        Assert.Equal(new Uri("http://localhost:5555/"), NesoBaseAddress.From(config));
    }

    [Fact]
    public void Adds_the_trailing_slash_so_relative_paths_resolve_under_the_base()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Neso:BaseUrl"] = "http://localhost:5555/v1" })
            .Build();

        Assert.Equal("/v1/", NesoBaseAddress.From(config).AbsolutePath);
    }

    [Fact]
    public void Rejects_a_value_that_is_not_an_absolute_http_address()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Neso:BaseUrl"] = "not a url" })
            .Build();

        Assert.Throws<InvalidOperationException>(() => NesoBaseAddress.From(config));
    }
}
