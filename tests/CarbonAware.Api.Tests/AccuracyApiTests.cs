using System.Net;
using System.Net.Http.Json;
using CarbonAware.Api.Contracts;
using CarbonAware.Domain;
using CarbonAware.TestSupport;
using Microsoft.EntityFrameworkCore;

namespace CarbonAware.Api.Tests;

public class AccuracyApiTests : IClassFixture<SqlServerFixture>, IAsyncLifetime
{
    // The factory's clock says 2026-12-03 12:10, so the last completed period starts at 12:00 on the 3rd.
    private static readonly DateTimeOffset Yesterday = DateTimeOffset.Parse("2026-12-02T12:00:00Z");

    private readonly SqlServerFixture _db;
    private readonly ApiFactory _factory;
    private readonly HttpClient _client;

    public AccuracyApiTests(SqlServerFixture db)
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
    public async Task National_ReportsErrorByLeadTimeAndTheProvidersOwnForecastError()
    {
        await AddSnapshot(18, Yesterday, leadMinutes: 120, forecast: 150);
        await AddNational(Yesterday, forecast: 130, actual: 100);

        var body = await _client.GetFromJsonAsync<NationalAccuracyResponse>("/api/accuracy/national?days=7");

        Assert.NotNull(body);
        Assert.Equal(7, body.Days);
        Assert.Equal(1, body.PublishedForecast.SampleSize);
        Assert.Equal(30, body.PublishedForecast.MeanAbsoluteErrorGco2PerKwh);
        var bucket = body.ByLeadTime.Single(b => b.Label == "1-3 h");
        Assert.Equal(1, bucket.SampleSize);
        Assert.Equal(50, bucket.MeanAbsoluteErrorGco2PerKwh);
        Assert.Equal(50, bucket.MeanAbsolutePercentError);
        Assert.Equal(6, body.ByLeadTime.Count);
    }

    [Fact]
    public async Task National_WithNoDataIsStillAnAnswerWithZeroSamples()
    {
        var response = await _client.GetAsync("/api/accuracy/national?days=7");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<NationalAccuracyResponse>();
        Assert.Equal(0, body!.PublishedForecast.SampleSize);
        Assert.Null(body.PublishedForecast.MeanAbsoluteErrorGco2PerKwh);
        Assert.All(body.ByLeadTime, b => Assert.Equal(0, b.SampleSize));
    }

    [Fact]
    public async Task National_OnlyCountsPeriodsInsideTheRequestedNumberOfDays()
    {
        var tenDaysAgo = DateTimeOffset.Parse("2026-11-23T12:00:00Z");
        await AddNational(tenDaysAgo, forecast: 130, actual: 100);

        var week = await _client.GetFromJsonAsync<NationalAccuracyResponse>("/api/accuracy/national?days=7");
        var fortnight = await _client.GetFromJsonAsync<NationalAccuracyResponse>("/api/accuracy/national?days=14");

        Assert.Equal(0, week!.PublishedForecast.SampleSize);
        Assert.Equal(1, fortnight!.PublishedForecast.SampleSize);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(15)]
    public async Task National_RejectsDaysOutsideTheSupportedRange(int days)
    {
        var response = await _client.GetAsync($"/api/accuracy/national?days={days}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Revisions_ReportHowMuchEarlierForecastsMovedForARegion()
    {
        await AddSnapshot(13, Yesterday, leadMinutes: 0, forecast: 200);
        await AddSnapshot(13, Yesterday, leadMinutes: 600, forecast: 170);

        var body = await _client.GetFromJsonAsync<RevisionResponse>("/api/accuracy/revisions?regionId=13&days=7");

        Assert.NotNull(body);
        Assert.Equal(13, body.RegionId);
        var bucket = body.ByLeadTime.Single(b => b.Label == "6-12 h");
        Assert.Equal(1, bucket.SampleSize);
        Assert.Equal(30, bucket.MeanAbsoluteErrorGco2PerKwh);
        Assert.Equal(15, bucket.MeanAbsolutePercentError);
    }

    [Theory]
    [InlineData("days=7")]
    [InlineData("regionId=0&days=7")]
    [InlineData("regionId=19&days=7")]
    [InlineData("regionId=13&days=0")]
    public async Task Revisions_RejectInvalidInput(string query)
    {
        var response = await _client.GetAsync($"/api/accuracy/revisions?{query}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private async Task AddSnapshot(int regionId, DateTimeOffset period, int leadMinutes, int forecast)
    {
        var slot = period.AddMinutes(-leadMinutes);
        await using var ctx = _db.CreateContext();
        ctx.ForecastSnapshots.Add(new ForecastSnapshot
        {
            RegionId = regionId,
            FetchSlot = slot,
            FetchedAt = slot,
            PeriodStart = period,
            LeadMinutes = leadMinutes,
            ForecastGco2PerKwh = forecast,
            IndexLabel = "moderate",
        });
        await ctx.SaveChangesAsync();
    }

    private async Task AddNational(DateTimeOffset period, int forecast, int actual)
    {
        await using var ctx = _db.CreateContext();
        ctx.NationalActuals.Add(new NationalActual { PeriodStart = period, ForecastGco2PerKwh = forecast, ActualGco2PerKwh = actual });
        await ctx.SaveChangesAsync();
    }
}
