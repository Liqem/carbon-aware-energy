using System.ComponentModel.DataAnnotations;
using CarbonAware.Api.Contracts;
using CarbonAware.Domain;
using CarbonAware.Infrastructure.Reading;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace CarbonAware.Api.Controllers;

/// <summary>Recommends when to run an appliance or charge a car.</summary>
[ApiController]
[Route("api/recommendations")]
[Produces("application/json")]
public class RecommendationsController(ForecastReader reader, TimeProvider clock) : ControllerBase
{
    private const int HorizonHours = 48;

    /// <summary>Finds the lowest-carbon window for a task of a given length.</summary>
    /// <param name="regionId">Region id from <c>GET /api/regions</c>.</param>
    /// <param name="durationMinutes">How long the task runs, 1 to 1440. Rounded up to whole half hours.</param>
    /// <param name="deadlineUtc">The task must finish by this time. Defaults to 24 hours from now.</param>
    /// <param name="powerKw">Optional power draw in kW (for example 2 for a washing machine, 7 for an EV charger). Adds energy and CO2 saved to the answer.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <response code="200">The recommended window.</response>
    /// <response code="400">An input is invalid, or the deadline is in the past.</response>
    /// <response code="404">No stored forecast, or no complete window fits before the deadline.</response>
    [HttpGet]
    [ProducesResponseType<RecommendationResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<RecommendationResponse>> Get(
        // BindRequired matters: without it a missing value is never bound, so [Range] is never checked
        // and the parameter silently becomes 0.
        [BindRequired, Range(1, 18)] int regionId,
        [BindRequired, Range(1, 1440)] int durationMinutes,
        DateTimeOffset? deadlineUtc = null,
        [Range(0.001, 100)] double? powerKw = null,
        CancellationToken ct = default)
    {
        var now = clock.GetUtcNow();
        var deadline = deadlineUtc ?? now.AddHours(24);
        if (deadline <= now)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, detail: "The deadline must be in the future.");
        }

        // Start from the current half hour so "run now" is a real option in the comparison.
        var notBefore = ForecastSlot.Floor(now);
        var stored = await reader.GetLatestAsync(regionId, notBefore, notBefore.AddHours(HorizonHours), ct);
        if (stored is null)
        {
            return Problem(statusCode: StatusCodes.Status404NotFound, detail: "No forecast has been stored for this region yet.");
        }

        var forecast = stored.Points.Select(p => new ForecastPoint(p.PeriodStart, p.Gco2PerKwh)).ToList();
        var window = BestWindowFinder.Find(forecast, notBefore, deadline, durationMinutes);
        if (window is null)
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                detail: "No complete window of that length fits before the deadline in the available forecast.");
        }

        double? energy = powerKw is null ? null : powerKw.Value * (window.End - window.Start).TotalHours;
        double? saved = energy is null ? null : (window.RunNowAverageGco2PerKwh - window.AverageGco2PerKwh) * energy;

        return new RecommendationResponse(
            regionId,
            stored.FetchSlot,
            window.Start,
            window.End,
            window.AverageGco2PerKwh,
            window.RunNowAverageGco2PerKwh,
            window.SavingPercent,
            energy,
            saved);
    }
}
