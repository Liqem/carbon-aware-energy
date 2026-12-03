using System.Security.Cryptography;
using System.Text;
using CarbonAware.Infrastructure.Ingestion;
using CarbonAware.Infrastructure.Neso;
using Microsoft.AspNetCore.Mvc;

namespace CarbonAware.Api.Controllers;

/// <summary>Triggers a data fetch. Called by the scheduler, not by users.</summary>
[ApiController]
[Route("api/ingest")]
[Produces("application/json")]
public class IngestController(IngestionService ingestion, IConfiguration config) : ControllerBase
{
    /// <summary>Fetches the latest forecasts from the data provider and stores them.</summary>
    /// <remarks>Safe to call repeatedly: a second call in the same half hour adds nothing.</remarks>
    /// <param name="apiKey">Shared secret in the <c>X-Api-Key</c> header.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <response code="200">What was stored.</response>
    /// <response code="401">Missing or wrong key.</response>
    /// <response code="502">The data provider failed.</response>
    /// <response code="503">No key is configured, so the endpoint is switched off.</response>
    [HttpPost]
    [ProducesResponseType<IngestionResult>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<IngestionResult>> Post([FromHeader(Name = "X-Api-Key")] string? apiKey, CancellationToken ct)
    {
        var expected = config["Ingestion:ApiKey"];
        if (string.IsNullOrEmpty(expected))
        {
            // Fail closed: an unconfigured server must not accept unauthenticated writes.
            return Problem(statusCode: StatusCodes.Status503ServiceUnavailable, detail: "Ingestion is not enabled on this server.");
        }

        // Constant-time comparison so response timing cannot be used to guess the key.
        var supplied = Encoding.UTF8.GetBytes(apiKey ?? "");
        if (!CryptographicOperations.FixedTimeEquals(supplied, Encoding.UTF8.GetBytes(expected)))
        {
            return Problem(statusCode: StatusCodes.Status401Unauthorized, detail: "Missing or invalid API key.");
        }

        try
        {
            return await ingestion.RunAsync(ct);
        }
        catch (NesoApiException ex)
        {
            return Problem(statusCode: StatusCodes.Status502BadGateway, detail: ex.Message);
        }
    }
}
