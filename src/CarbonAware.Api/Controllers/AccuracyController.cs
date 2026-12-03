using System.ComponentModel.DataAnnotations;
using CarbonAware.Api.Contracts;
using CarbonAware.Domain;
using CarbonAware.Infrastructure.Reading;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace CarbonAware.Api.Controllers;

/// <summary>How accurate the carbon forecasts have been.</summary>
[ApiController]
[Route("api/accuracy")]
[Produces("application/json")]
public class AccuracyController(AccuracyReader reader, TimeProvider clock) : ControllerBase
{
    private const int MaxDays = 14; // the data provider's history endpoint allows at most 14 days per request

    /// <summary>Forecast error for Great Britain as a whole, measured against actual values.</summary>
    /// <remarks>
    /// Two views. <c>byLeadTime</c> compares every GB forecast we stored with the measured value for the same
    /// half hour, grouped by how far ahead the forecast was made. It only fills in as the app collects data.
    /// <c>publishedForecast</c> compares the provider's own published forecast with the measured value over the
    /// whole window; the provider does not say how far ahead that forecast was made, so it is one overall figure.
    /// </remarks>
    /// <param name="days">How many days back to look, 1 to 14. Only completed half hours are included.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <response code="200">The statistics. Sample sizes of 0 mean no data yet, not perfect accuracy.</response>
    /// <response code="400">Days is outside 1 to 14.</response>
    [HttpGet("national")]
    [ProducesResponseType<NationalAccuracyResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<NationalAccuracyResponse> National([BindRequired, Range(1, MaxDays)] int days, CancellationToken ct)
    {
        var (start, end) = Window(days);
        var published = AccuracyCalculator.Summarise(await reader.GetPublishedForecastPairsAsync(start, end, ct));
        var byLead = AccuracyCalculator.ByLeadBucket(await reader.GetNationalPairsAsync(start, end, ct));

        return new NationalAccuracyResponse(days, start, end, ToDto(published), byLead.Select(ToDto).ToList());
    }

    /// <summary>How much a region's forecasts changed as the period got closer.</summary>
    /// <remarks>
    /// Regions have no measured values, so this is not accuracy. It compares each earlier forecast with the
    /// near-term forecast for the same half hour. A large revision means an early forecast was a poor guide.
    /// </remarks>
    /// <param name="regionId">Region id from <c>GET /api/regions</c>.</param>
    /// <param name="days">How many days back to look, 1 to 14.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <response code="200">The statistics. Sample sizes of 0 mean no data yet.</response>
    /// <response code="400">Region or days is invalid.</response>
    [HttpGet("revisions")]
    [ProducesResponseType<RevisionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<RevisionResponse> Revisions(
        [BindRequired, Range(1, 18)] int regionId,
        [BindRequired, Range(1, MaxDays)] int days,
        CancellationToken ct)
    {
        var (start, end) = Window(days);
        var byLead = AccuracyCalculator.ByLeadBucket(await reader.GetRevisionPairsAsync(regionId, start, end, ct));

        return new RevisionResponse(regionId, days, start, end, byLead.Select(ToDto).ToList());
    }

    // Only completed half hours: the period in progress has no measured value yet.
    private (DateTimeOffset Start, DateTimeOffset End) Window(int days)
    {
        var end = ForecastSlot.Floor(clock.GetUtcNow());
        return (end.AddDays(-days), end);
    }

    private static AccuracySummaryDto ToDto(AccuracySummary s) =>
        new(s.SampleSize, s.MeanAbsoluteError, s.MeanAbsolutePercentError);

    private static AccuracyBucketDto ToDto(AccuracyBucket b) =>
        new(b.Label, b.FromLeadMinutes, b.ToLeadMinutes, b.Summary.SampleSize, b.Summary.MeanAbsoluteError, b.Summary.MeanAbsolutePercentError);
}
