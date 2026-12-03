using System.Net;

namespace CarbonAware.Infrastructure.Neso;

/// <summary>Thrown when the NESO API answers with a non-success status code.</summary>
public sealed class NesoApiException(HttpStatusCode statusCode, string requestPath)
    : Exception($"NESO API returned {(int)statusCode} for {requestPath}")
{
    /// <summary>The HTTP status the API returned.</summary>
    public HttpStatusCode StatusCode { get; } = statusCode;
}
