using CarbonAware.Domain;
using CarbonAware.Infrastructure.Neso;
using CarbonAware.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CarbonAware.Infrastructure.Ingestion;

/// <summary>What one ingestion run did.</summary>
public sealed record IngestionResult(DateTimeOffset Slot, int SnapshotsAdded, int ActualsUpserted);

/// <summary>
/// Fetches the latest forecasts and stores them. Designed to be run every half hour and to be
/// safe to run more often, or twice by mistake.
/// </summary>
public sealed class IngestionService(INesoClient neso, CarbonDbContext db, TimeProvider clock) : IIngestionRunner
{
    // The national series is re-read over this window so actuals published late get filled in, and so a
    // fresh database has a week of history for the accuracy page straight away. The API allows up to 14 days.
    private static readonly TimeSpan NationalLookBack = TimeSpan.FromDays(7);

    /// <inheritdoc />
    public async Task<IngestionResult> RunAsync(CancellationToken ct = default)
    {
        var now = clock.GetUtcNow();
        var slot = ForecastSlot.Floor(now);

        var added = await StoreRegionalSnapshotsAsync(now, slot, ct);
        var upserted = await UpsertNationalAsync(slot, ct);

        await db.SaveChangesAsync(ct);
        return new IngestionResult(slot, added, upserted);
    }

    private async Task<int> StoreRegionalSnapshotsAsync(DateTimeOffset now, DateTimeOffset slot, CancellationToken ct)
    {
        var points = await neso.GetRegionalForecastsAsync(slot, ct);

        // Check what this slot already holds. The unique index would also reject duplicates, but
        // checking first means a retry is a quiet no-op instead of an exception.
        var existing = (await db.ForecastSnapshots
                .Where(s => s.FetchSlot == slot)
                .Select(s => new { s.RegionId, s.PeriodStart })
                .ToListAsync(ct))
            .Select(s => (s.RegionId, s.PeriodStart))
            .ToHashSet();

        var fresh = points
            .Where(p => !existing.Contains((p.RegionId, p.PeriodStart)))
            .Select(p => new ForecastSnapshot
            {
                RegionId = p.RegionId,
                FetchSlot = slot,
                FetchedAt = now,
                PeriodStart = p.PeriodStart,
                LeadMinutes = ForecastSlot.LeadMinutes(p.PeriodStart, slot),
                ForecastGco2PerKwh = p.ForecastGco2PerKwh,
                IndexLabel = p.IndexLabel,
            })
            .ToList();

        db.ForecastSnapshots.AddRange(fresh);
        return fresh.Count;
    }

    private async Task<int> UpsertNationalAsync(DateTimeOffset slot, CancellationToken ct)
    {
        var from = slot - NationalLookBack;
        var points = await neso.GetNationalAsync(from, slot, ct);

        if (points.Count == 0)
        {
            return 0;
        }

        // Look up by the periods the API actually returned, not the window we asked for: the API
        // aligns its first period backwards, so it can start before `from`.
        var earliest = points.Min(p => p.PeriodStart);
        var latest = points.Max(p => p.PeriodStart);
        var existing = await db.NationalActuals
            .Where(n => n.PeriodStart >= earliest && n.PeriodStart <= latest)
            .ToDictionaryAsync(n => n.PeriodStart, ct);

        var changed = 0;
        foreach (var point in points)
        {
            if (!existing.TryGetValue(point.PeriodStart, out var row))
            {
                db.NationalActuals.Add(new NationalActual
                {
                    PeriodStart = point.PeriodStart,
                    ForecastGco2PerKwh = point.ForecastGco2PerKwh,
                    ActualGco2PerKwh = point.ActualGco2PerKwh,
                });
                changed++;
            }
            else if (row.ActualGco2PerKwh != point.ActualGco2PerKwh || row.ForecastGco2PerKwh != point.ForecastGco2PerKwh)
            {
                row.ForecastGco2PerKwh = point.ForecastGco2PerKwh;
                row.ActualGco2PerKwh = point.ActualGco2PerKwh;
                changed++;
            }
        }

        return changed;
    }
}
