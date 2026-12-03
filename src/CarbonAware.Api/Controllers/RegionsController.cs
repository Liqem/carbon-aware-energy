using System.ComponentModel.DataAnnotations;
using CarbonAware.Api.Contracts;
using CarbonAware.Infrastructure.Persistence;
using CarbonAware.Infrastructure.Reading;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CarbonAware.Api.Controllers;

/// <summary>Regions and their carbon intensity forecasts.</summary>
[ApiController]
[Route("api/regions")]
[Produces("application/json")]
public class RegionsController(CarbonDbContext db, ForecastReader reader, TimeProvider clock) : ControllerBase
{
    /// <summary>Lists the 18 regions the data provider covers.</summary>
    /// <response code="200">All regions, ordered by id.</response>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<RegionDto>>(StatusCodes.Status200OK)]
    public async Task<IReadOnlyList<RegionDto>> List(CancellationToken ct) =>
        await db.Regions.OrderBy(r => r.Id).Select(r => new RegionDto(r.Id, r.ShortName)).ToListAsync(ct);

    /// <summary>Gets the latest stored forecast for a region, starting from the current half hour.</summary>
    /// <param name="regionId">Region id from <c>GET /api/regions</c>.</param>
    /// <param name="hours">How many hours ahead to return, 1 to 48. Defaults to 24.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <response code="200">The forecast.</response>
    /// <response code="400">Hours is outside 1 to 48.</response>
    /// <response code="404">Unknown region, or no forecast has been stored for it yet.</response>
    [HttpGet("{regionId:int}/forecast")]
    [ProducesResponseType<ForecastResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ForecastResponse>> Forecast(int regionId, [Range(1, 48)] int hours = 24, CancellationToken ct = default)
    {
        if (!await db.Regions.AnyAsync(r => r.Id == regionId, ct))
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, detail: $"Region {regionId} does not exist.");
        }

        // The current period started up to 30 minutes ago and is still the most relevant one.
        var from = Domain.ForecastSlot.Floor(clock.GetUtcNow());
        var stored = await reader.GetLatestAsync(regionId, from, from.AddHours(hours), ct);

        if (stored is null)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, detail: "No forecast has been stored for this region yet.");
        }

        return new ForecastResponse(
            regionId,
            stored.FetchSlot,
            stored.Points.Select(p => new ForecastPointDto(p.PeriodStart, p.Gco2PerKwh, p.IndexLabel)).ToList());
    }
}
