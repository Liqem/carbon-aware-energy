using CarbonAware.Domain;
using CarbonAware.Infrastructure.Reading;
using CarbonAware.TestSupport;
using Microsoft.EntityFrameworkCore;

namespace CarbonAware.Infrastructure.Tests;

public class AccuracyReaderTests : IClassFixture<SqlServerFixture>, IAsyncLifetime
{
    private static readonly DateTimeOffset Period = DateTimeOffset.Parse("2026-12-02T12:00:00Z");
    private static readonly DateTimeOffset From = DateTimeOffset.Parse("2026-12-01T00:00:00Z");
    private static readonly DateTimeOffset To = DateTimeOffset.Parse("2026-12-03T00:00:00Z");

    private readonly SqlServerFixture _fixture;

    public AccuracyReaderTests(SqlServerFixture fixture) => _fixture = fixture;

    public async Task InitializeAsync()
    {
        await using var db = _fixture.CreateContext();
        await db.ForecastSnapshots.ExecuteDeleteAsync();
        await db.NationalActuals.ExecuteDeleteAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task NationalPairs_MatchEachGbForecastWithTheActualForThatPeriod()
    {
        await AddSnapshot(18, Period, leadMinutes: 120, forecast: 150);
        await AddSnapshot(18, Period, leadMinutes: 1440, forecast: 90);
        await AddNational(Period, forecast: 130, actual: 100);

        var pairs = await Read(r => r.GetNationalPairsAsync(From, To));

        Assert.Equal(2, pairs.Count);
        Assert.Contains(new ForecastPair(120, 150, 100), pairs);
        Assert.Contains(new ForecastPair(1440, 90, 100), pairs);
    }

    [Fact]
    public async Task NationalPairs_UseOnlyTheGbRegionAndOnlyPeriodsWithAnActual()
    {
        await AddSnapshot(13, Period, 120, 150); // London is not the national series
        await AddSnapshot(18, Period.AddMinutes(30), 120, 150); // no actual yet for this period
        await AddNational(Period, forecast: 130, actual: 100);
        await AddNational(Period.AddMinutes(30), forecast: 130, actual: null);

        var pairs = await Read(r => r.GetNationalPairsAsync(From, To));

        Assert.Empty(pairs);
    }

    [Fact]
    public async Task NationalPairs_RespectTheRequestedWindow()
    {
        var outside = DateTimeOffset.Parse("2026-11-20T12:00:00Z");
        await AddSnapshot(18, outside, 120, 150);
        await AddNational(outside, 130, 100);

        var pairs = await Read(r => r.GetNationalPairsAsync(From, To));

        Assert.Empty(pairs);
    }

    [Fact]
    public async Task PublishedPairs_ComparetheProvidersForecastWithTheActual()
    {
        await AddNational(Period, forecast: 130, actual: 100);
        await AddNational(Period.AddMinutes(30), forecast: null, actual: 100); // nothing to compare
        await AddNational(Period.AddMinutes(60), forecast: 130, actual: null);

        var pairs = await Read(r => r.GetPublishedForecastPairsAsync(From, To));

        Assert.Single(pairs);
        Assert.Equal(130, pairs[0].Forecast);
        Assert.Equal(100, pairs[0].Reference);
    }

    [Fact]
    public async Task RevisionPairs_CompareEarlierForecastsWithTheNearTermForecastForTheSamePeriod()
    {
        await AddSnapshot(13, Period, leadMinutes: 0, forecast: 200, fetchSlot: Period);
        await AddSnapshot(13, Period, leadMinutes: 120, forecast: 250);
        await AddSnapshot(13, Period, leadMinutes: 600, forecast: 170);

        var pairs = await Read(r => r.GetRevisionPairsAsync(13, From, To));

        Assert.Equal(2, pairs.Count); // the lead 0 forecast is the reference, not compared with itself
        Assert.Contains(new ForecastPair(120, 250, 200), pairs);
        Assert.Contains(new ForecastPair(600, 170, 200), pairs);
    }

    [Fact]
    public async Task RevisionPairs_AreEmptyWithoutANearTermForecast()
    {
        await AddSnapshot(13, Period, leadMinutes: 120, forecast: 250);

        Assert.Empty(await Read(r => r.GetRevisionPairsAsync(13, From, To)));
    }

    [Fact]
    public async Task RevisionPairs_StayWithinTheRequestedRegion()
    {
        await AddSnapshot(5, Period, leadMinutes: 0, forecast: 200, fetchSlot: Period);
        await AddSnapshot(5, Period, leadMinutes: 120, forecast: 250);

        Assert.Empty(await Read(r => r.GetRevisionPairsAsync(13, From, To)));
    }

    private async Task<List<ForecastPair>> Read(Func<AccuracyReader, Task<List<ForecastPair>>> query)
    {
        await using var db = _fixture.CreateContext();
        return await query(new AccuracyReader(db));
    }

    private async Task AddSnapshot(int regionId, DateTimeOffset period, int leadMinutes, int forecast, DateTimeOffset? fetchSlot = null)
    {
        var slot = fetchSlot ?? period.AddMinutes(-leadMinutes);
        await using var db = _fixture.CreateContext();
        db.ForecastSnapshots.Add(new ForecastSnapshot
        {
            RegionId = regionId,
            FetchSlot = slot,
            FetchedAt = slot,
            PeriodStart = period,
            LeadMinutes = leadMinutes,
            ForecastGco2PerKwh = forecast,
            IndexLabel = "moderate",
        });
        await db.SaveChangesAsync();
    }

    private async Task AddNational(DateTimeOffset period, int? forecast, int? actual)
    {
        await using var db = _fixture.CreateContext();
        db.NationalActuals.Add(new NationalActual { PeriodStart = period, ForecastGco2PerKwh = forecast, ActualGco2PerKwh = actual });
        await db.SaveChangesAsync();
    }
}
