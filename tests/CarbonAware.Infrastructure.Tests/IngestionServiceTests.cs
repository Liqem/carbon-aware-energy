using CarbonAware.Infrastructure.Ingestion;
using CarbonAware.Infrastructure.Neso;
using CarbonAware.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;

namespace CarbonAware.Infrastructure.Tests;

public class IngestionServiceTests : IClassFixture<SqlServerFixture>, IAsyncLifetime
{
    private static readonly DateTimeOffset Noon = DateTimeOffset.Parse("2026-12-03T12:14:00Z");

    private readonly SqlServerFixture _fixture;
    private readonly FakeTimeProvider _clock = new(Noon);
    private readonly FakeNesoClient _neso = new();

    public IngestionServiceTests(SqlServerFixture fixture) => _fixture = fixture;

    // Each test starts from empty snapshot and actual tables, but keeps the seeded regions.
    public async Task InitializeAsync()
    {
        await using var db = _fixture.CreateContext();
        await db.ForecastSnapshots.ExecuteDeleteAsync();
        await db.NationalActuals.ExecuteDeleteAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Migrations_SeedAllEighteenRegions()
    {
        await using var db = _fixture.CreateContext();

        Assert.Equal(18, await db.Regions.CountAsync());
        Assert.Equal("London", (await db.Regions.SingleAsync(r => r.Id == 13)).ShortName);
    }

    [Fact]
    public async Task Run_StoresOneSnapshotPerRegionAndPeriodWithLeadTime()
    {
        _neso.Regional = RegionalPoints(periods: 3, regions: [1, 13]);

        var result = await RunAsync();

        Assert.Equal(6, result.SnapshotsAdded);
        await using var db = _fixture.CreateContext();
        var london = await db.ForecastSnapshots
            .Where(s => s.RegionId == 13).OrderBy(s => s.PeriodStart).ToListAsync();
        Assert.Equal(DateTimeOffset.Parse("2026-12-03T12:00:00Z"), london[0].FetchSlot);
        Assert.Equal(Noon, london[0].FetchedAt);
        // First period starts at 11:30, so it is already underway: negative lead time.
        Assert.Equal(new[] { -30, 0, 30 }, london.Select(s => s.LeadMinutes).ToArray());
    }

    [Fact]
    public async Task Run_TwiceInTheSameSlot_DoesNotDuplicateRows()
    {
        _neso.Regional = RegionalPoints(periods: 2, regions: [1, 13]);

        await RunAsync();
        _clock.Advance(TimeSpan.FromMinutes(5)); // still inside the 12:00 slot
        var second = await RunAsync();

        Assert.Equal(0, second.SnapshotsAdded);
        await using var db = _fixture.CreateContext();
        Assert.Equal(4, await db.ForecastSnapshots.CountAsync());
    }

    [Fact]
    public async Task Run_InTheNextSlot_KeepsHistoryAndAddsNewSnapshots()
    {
        _neso.Regional = RegionalPoints(periods: 2, regions: [13]);
        await RunAsync();

        _clock.Advance(TimeSpan.FromMinutes(30)); // 12:44, slot 12:30
        await RunAsync();

        await using var db = _fixture.CreateContext();
        Assert.Equal(4, await db.ForecastSnapshots.CountAsync());
        Assert.Equal(2, await db.ForecastSnapshots.Select(s => s.FetchSlot).Distinct().CountAsync());
    }

    [Fact]
    public async Task Run_UpsertsNationalActuals_WhenTheActualArrivesLater()
    {
        var period = DateTimeOffset.Parse("2026-12-03T11:30:00Z");
        _neso.Regional = RegionalPoints(periods: 1, regions: [13]);
        _neso.National = [new NationalPoint(period, 200, null)];
        await RunAsync();

        _neso.National = [new NationalPoint(period, 200, 190)];
        _clock.Advance(TimeSpan.FromMinutes(30));
        await RunAsync();

        await using var db = _fixture.CreateContext();
        var row = await db.NationalActuals.SingleAsync();
        Assert.Equal(190, row.ActualGco2PerKwh);
    }

    [Fact]
    public async Task Run_Twice_WhenApiReturnsAPeriodBeforeTheRequestedWindow_DoesNotDuplicate()
    {
        // Found by a live smoke test: the API aligns the first period backwards, so it can start
        // before the "from" we asked for. A lookup limited to the requested window missed it.
        var slot = DateTimeOffset.Parse("2026-12-03T12:00:00Z");
        var beforeWindow = slot.AddHours(-48).AddMinutes(-30);
        _neso.Regional = RegionalPoints(periods: 1, regions: [13]);
        _neso.National = [new NationalPoint(beforeWindow, 100, 90)];

        await RunAsync();
        await RunAsync();

        await using var db = _fixture.CreateContext();
        Assert.Equal(1, await db.NationalActuals.CountAsync());
    }

    private Task<IngestionResult> RunAsync()
    {
        // A fresh context per run mirrors production, where each scheduled run is a new scope.
        var db = _fixture.CreateContext();
        return new IngestionService(_neso, db, _clock).RunAsync();
    }

    private static List<RegionalForecastPoint> RegionalPoints(int periods, int[] regions)
    {
        var first = DateTimeOffset.Parse("2026-12-03T11:30:00Z");
        return (from p in Enumerable.Range(0, periods)
                from r in regions
                select new RegionalForecastPoint(r, first.AddMinutes(30 * p), 100 + r + p, "moderate")).ToList();
    }

    private sealed class FakeNesoClient : INesoClient
    {
        public List<RegionalForecastPoint> Regional { get; set; } = [];
        public List<NationalPoint> National { get; set; } = [];

        public Task<IReadOnlyList<RegionalForecastPoint>> GetRegionalForecastsAsync(DateTimeOffset from, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<RegionalForecastPoint>>(Regional);

        public Task<IReadOnlyList<NationalPoint>> GetNationalAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<NationalPoint>>(National);
    }
}
