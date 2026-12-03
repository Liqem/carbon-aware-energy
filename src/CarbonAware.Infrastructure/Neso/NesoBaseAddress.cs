using Microsoft.Extensions.Configuration;

namespace CarbonAware.Infrastructure.Neso;

/// <summary>
/// Reads the NESO API address from configuration. It is a setting so end-to-end tests can point the
/// API at a local stub instead of the live service.
/// </summary>
public static class NesoBaseAddress
{
    /// <summary>The public NESO Carbon Intensity API.</summary>
    public static readonly Uri Default = new("https://api.carbonintensity.org.uk/");

    /// <summary>Returns <c>Neso:BaseUrl</c> if set, otherwise <see cref="Default"/>.</summary>
    /// <exception cref="InvalidOperationException">The setting is not an absolute http or https address.</exception>
    public static Uri From(IConfiguration configuration)
    {
        var value = configuration["Neso:BaseUrl"];
        if (string.IsNullOrWhiteSpace(value))
        {
            return Default;
        }

        // A trailing slash matters: without it, HttpClient would drop the last path segment when
        // resolving a relative path like "regional/intensity/...".
        if (!Uri.TryCreate(value.TrimEnd('/') + "/", UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new InvalidOperationException($"Neso:BaseUrl must be an absolute http or https address, but was '{value}'.");
        }

        return uri;
    }
}
