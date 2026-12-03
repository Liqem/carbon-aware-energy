using System.Net;
using System.Net.Http.Json;
using CarbonAware.Api.Contracts;
using CarbonAware.Domain;
using CarbonAware.Infrastructure.Ingestion;
using CarbonAware.Infrastructure.Neso;
using CarbonAware.TestSupport;
using Microsoft.EntityFrameworkCore;

namespace CarbonAware.Api.Tests;

public class ApiTests : IClassFixture<SqlServerFixture>, IAsyncLifetime
{
    private static readonly DateTimeOffset Slot = DateTimeOffset.Parse("2026-12-03T12:00:00Z");

    private readonly SqlServerFixture _db;
    private readonly ApiFactory _factory;
    private readonly HttpClient _client;

    public ApiTests(SqlServerFixture db)
    {
        _db = db;
        _factory = new ApiFactory(db);
        _client = _factory.CreateClient();
    }

    public async Task InitializeAsync()
    {
        await using var ctx = _db.CreateContext();
        await ctx.ForecastSnapshots.ExecuteDeleteAsync();
        await ctx.NationalActuals.ExecuteDeleteAsync();
    }

    public Task DisposeAsync()
    {
        _client.Dispose();
        _factory.Dispose();
        return Task.CompletedTask;
    }

    [Fact]
    public async Task Regions_ReturnsAllEighteen()
    {
        var regions = await _client.GetFromJsonAsync<List<RegionDto>>("/api/regions");

        Assert.NotNull(regions);
        Assert.Equal(18, regions.Count);
        Assert.Contains(regions, r => r is { Id: 13, Name: "London" });
    }

    [Fact]
    public async Task Forecast_ReturnsTheLatestSnapshotFromTheCurrentPeriodOnwards()
    {
        // An older fetch slot with very different numbers proves only the newest forecast is used.
        await SeedAsync(fetchSlot: Slot.AddMinutes(-30), regionId: 13, values: [999, 999, 999, 999, 999]);
        await SeedAsync(fetchSlot: Slot, regionId: 13, values: [300, 300, 100, 100, 200]);

        var body = await _client.GetFromJsonAsync<ForecastResponse>("/api/regions/13/forecast?hours=2");

        Assert.NotNull(body);
        Assert.Equal(Slot, body.ForecastIssuedAt);
        Assert.Equal(new[] { 300, 300, 100, 100 }, body.Points.Select(p => p.Gco2PerKwh).ToArray());
        Assert.Equal(Slot, body.Points[0].PeriodStart);
    }

    [Fact]
    public async Task Forecast_ForAnUnknownRegion_Is404()
    {
        var response = await _client.GetAsync("/api/regions/99/forecast");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Forecast_WhenNothingIsStoredYet_Is404WithAHelpfulMessage()
    {
        var response = await _client.GetAsync("/api/regions/1/forecast");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains("No forecast", await response.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(49)]
    public async Task Forecast_RejectsHoursOutsideTheSupportedRange(int hours)
    {
        var response = await _client.GetAsync($"/api/regions/13/forecast?hours={hours}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Recommendation_FindsTheGreenestWindowAndWorksOutTheSaving()
    {
        await SeedAsync(Slot, 13, [300, 300, 100, 100, 200, 200]);

        var body = await _client.GetFromJsonAsync<RecommendationResponse>(
            "/api/recommendations?regionId=13&durationMinutes=60&deadlineUtc=2026-12-03T15:00:00Z&powerKw=2");

        Assert.NotNull(body);
        Assert.Equal(DateTimeOffset.Parse("2026-12-03T13:00:00Z"), body.Start);
        Assert.Equal(DateTimeOffset.Parse("2026-12-03T14:00:00Z"), body.End);
        Assert.Equal(100, body.AverageGco2PerKwh);
        Assert.Equal(300, body.RunNowAverageGco2PerKwh);
        Assert.Equal(66.7, body.SavingPercent, precision: 1);
        // 2 kW for 1 hour is 2 kWh, and (300 - 100) g/kWh x 2 kWh is 400 g.
        Assert.Equal(2, body.EnergyKwh);
        Assert.Equal(400, body.GramsCo2Saved);
    }

    [Fact]
    public async Task Recommendation_WithoutPower_OmitsEnergyFigures()
    {
        await SeedAsync(Slot, 13, [300, 100, 100, 100]);

        var body = await _client.GetFromJsonAsync<RecommendationResponse>(
            "/api/recommendations?regionId=13&durationMinutes=30&deadlineUtc=2026-12-03T14:00:00Z");

        Assert.NotNull(body);
        Assert.Null(body.EnergyKwh);
        Assert.Null(body.GramsCo2Saved);
    }

    [Fact]
    public async Task Recommendation_WhenNoWindowFits_Is404()
    {
        await SeedAsync(Slot, 13, [300, 100]);

        var response = await _client.GetAsync(
            "/api/recommendations?regionId=13&durationMinutes=240&deadlineUtc=2026-12-03T20:00:00Z");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData("regionId=13&durationMinutes=0")]
    [InlineData("regionId=13&durationMinutes=2000")]
    [InlineData("regionId=13&durationMinutes=60&powerKw=-1")]
    [InlineData("durationMinutes=60")]
    [InlineData("regionId=13")]
    public async Task Recommendation_RejectsInvalidInput(string query)
    {
        var response = await _client.GetAsync($"/api/recommendations?{query}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Ingest_WithoutTheKey_Is401()
    {
        var response = await _client.PostAsync("/api/ingest", null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Ingest_WithTheWrongKey_Is401()
    {
        var response = await Post("/api/ingest", "wrong-key");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Ingest_WithTheRightKey_StoresSnapshots()
    {
        _factory.Neso.Regional = [new RegionalForecastPoint(13, Slot, 123, "moderate")];

        var response = await Post("/api/ingest", "test-key");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<IngestionResult>();
        Assert.Equal(1, result!.SnapshotsAdded);
        await using var ctx = _db.CreateContext();
        Assert.Equal(1, await ctx.ForecastSnapshots.CountAsync());
    }

    [Fact]
    public async Task Ingest_WhenNoKeyIsConfigured_IsDisabled()
    {
        using var unconfigured = new ApiFactory(_db, ingestApiKey: null);
        using var client = unconfigured.CreateClient();

        var response = await client.PostAsync("/api/ingest", null);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }

    [Fact]
    public async Task Health_ReportsHealthyWhenTheDatabaseIsReachable()
    {
        var response = await _client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task OpenApiDocument_ListsTheEndpoints()
    {
        var json = await _client.GetStringAsync("/swagger/v1/swagger.json");

        Assert.Contains("/api/recommendations", json);
        Assert.Contains("/api/regions/{regionId}/forecast", json);
    }

    private Task<HttpResponseMessage> Post(string url, string apiKey)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, url);
        request.Headers.Add("X-Api-Key", apiKey);
        return _client.SendAsync(request);
    }

    private async Task SeedAsync(DateTimeOffset fetchSlot, int regionId, int[] values)
    {
        await using var ctx = _db.CreateContext();
        for (var i = 0; i < values.Length; i++)
        {
            var period = Slot.AddMinutes(30 * i);
            ctx.ForecastSnapshots.Add(new ForecastSnapshot
            {
                RegionId = regionId,
                FetchSlot = fetchSlot,
                FetchedAt = fetchSlot,
                PeriodStart = period,
                LeadMinutes = ForecastSlot.LeadMinutes(period, fetchSlot),
                ForecastGco2PerKwh = values[i],
                IndexLabel = "moderate",
            });
        }

        await ctx.SaveChangesAsync();
    }
}
