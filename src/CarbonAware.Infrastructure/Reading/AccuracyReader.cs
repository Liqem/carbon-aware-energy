using CarbonAware.Domain;
using CarbonAware.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CarbonAware.Infrastructure.Reading;

/// <summary>
/// Pairs stored forecasts with whatever they should be judged against. Returns plain pairs and leaves
/// the statistics to <see cref="AccuracyCalculator"/>, so the maths and the SQL are tested separately.
/// All windows are on the period start, in [windowStart, windowEnd).
/// </summary>
public sealed class AccuracyReader(CarbonDbContext db)
{
    /// <summary>
    /// Every stored GB forecast, at every lead time, paired with the measured national value for the same period.
    /// Periods without a measured value yet are skipped.
    /// </summary>
    /// <param name="windowStart">Inclusive start of the periods to include.</param>
    /// <param name="windowEnd">Exclusive end of the periods to include.</param>
    /// <param name="ct">Cancellation token.</param>
    public async Task<List<ForecastPair>> GetNationalPairsAsync(DateTimeOffset windowStart, DateTimeOffset windowEnd, CancellationToken ct = default)
    {
        var rows = await (
            from s in db.ForecastSnapshots
            join n in db.NationalActuals on s.PeriodStart equals n.PeriodStart
            where s.RegionId == RegionIds.Gb && n.ActualGco2PerKwh != null && s.PeriodStart >= windowStart && s.PeriodStart < windowEnd
            select new { s.LeadMinutes, s.ForecastGco2PerKwh, Actual = n.ActualGco2PerKwh!.Value })
            .ToListAsync(ct);

        return rows.Select(r => new ForecastPair(r.LeadMinutes, r.ForecastGco2PerKwh, r.Actual)).ToList();
    }

    /// <summary>
    /// The data provider's own published national forecast against the measured value. The history
    /// endpoint does not say how far ahead that forecast was made, so the lead time is recorded as 0
    /// and callers should treat this as one overall figure, not a per-lead-time one.
    /// </summary>
    /// <param name="windowStart">Inclusive start of the periods to include.</param>
    /// <param name="windowEnd">Exclusive end of the periods to include.</param>
    /// <param name="ct">Cancellation token.</param>
    public async Task<List<ForecastPair>> GetPublishedForecastPairsAsync(DateTimeOffset windowStart, DateTimeOffset windowEnd, CancellationToken ct = default)
    {
        var rows = await db.NationalActuals
            .Where(n => n.ForecastGco2PerKwh != null && n.ActualGco2PerKwh != null && n.PeriodStart >= windowStart && n.PeriodStart < windowEnd)
            .Select(n => new { Forecast = n.ForecastGco2PerKwh!.Value, Actual = n.ActualGco2PerKwh!.Value })
            .ToListAsync(ct);

        return rows.Select(r => new ForecastPair(0, r.Forecast, r.Actual)).ToList();
    }

    /// <summary>
    /// For one region, each earlier forecast paired with the near-term forecast (lead 0) for the same period.
    /// Regions have no measured values, so this shows how much a forecast moved, not how right it was
    /// (see ADR 0002).
    /// </summary>
    /// <param name="regionId">Region id.</param>
    /// <param name="windowStart">Inclusive start of the periods to include.</param>
    /// <param name="windowEnd">Exclusive end of the periods to include.</param>
    /// <param name="ct">Cancellation token.</param>
    public async Task<List<ForecastPair>> GetRevisionPairsAsync(int regionId, DateTimeOffset windowStart, DateTimeOffset windowEnd, CancellationToken ct = default)
    {
        var rows = await (
            from s in db.ForecastSnapshots
            join r in db.ForecastSnapshots on new { s.RegionId, s.PeriodStart } equals new { r.RegionId, r.PeriodStart }
            where s.RegionId == regionId && r.LeadMinutes == 0 && s.LeadMinutes > 0 && s.PeriodStart >= windowStart && s.PeriodStart < windowEnd
            select new { s.LeadMinutes, s.ForecastGco2PerKwh, Reference = r.ForecastGco2PerKwh })
            .ToListAsync(ct);

        return rows.Select(r => new ForecastPair(r.LeadMinutes, r.ForecastGco2PerKwh, r.Reference)).ToList();
    }
}
