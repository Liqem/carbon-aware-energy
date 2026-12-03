using CarbonAware.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CarbonAware.Infrastructure.Reading;

/// <summary>One stored forecast value.</summary>
public sealed record StoredForecastPoint(DateTimeOffset PeriodStart, int Gco2PerKwh, string IndexLabel);

/// <summary>A region's forecast as of the most recent fetch.</summary>
/// <param name="RegionId">The region.</param>
/// <param name="FetchSlot">When this forecast was fetched (the half-hour slot).</param>
/// <param name="Points">Forecast values in time order.</param>
public sealed record StoredForecast(int RegionId, DateTimeOffset FetchSlot, IReadOnlyList<StoredForecastPoint> Points);

/// <summary>Reads forecasts back out of the snapshot table.</summary>
public sealed class ForecastReader(CarbonDbContext db)
{
    /// <summary>
    /// Gets the newest stored forecast for a region, limited to periods starting in [from, to).
    /// </summary>
    /// <remarks>
    /// The snapshot table holds many versions of each period. Users want the newest, which is every
    /// row from the latest fetch slot. Mixing slots would blend old and new forecasts.
    /// </remarks>
    /// <param name="regionId">Region id.</param>
    /// <param name="from">Inclusive start of the periods to return.</param>
    /// <param name="to">Exclusive end of the periods to return.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>The forecast, or null if nothing has been stored for the region.</returns>
    public async Task<StoredForecast?> GetLatestAsync(int regionId, DateTimeOffset from, DateTimeOffset to, CancellationToken ct = default)
    {
        var slot = await db.ForecastSnapshots
            .Where(s => s.RegionId == regionId)
            .MaxAsync(s => (DateTimeOffset?)s.FetchSlot, ct);

        if (slot is null)
        {
            return null;
        }

        var points = await db.ForecastSnapshots
            .Where(s => s.RegionId == regionId && s.FetchSlot == slot && s.PeriodStart >= from && s.PeriodStart < to)
            .OrderBy(s => s.PeriodStart)
            .Select(s => new StoredForecastPoint(s.PeriodStart, s.ForecastGco2PerKwh, s.IndexLabel))
            .ToListAsync(ct);

        return new StoredForecast(regionId, slot.Value, points);
    }
}
