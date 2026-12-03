using System.Net;
using System.Text;
using CarbonAware.Infrastructure.Neso;

namespace CarbonAware.Infrastructure.Tests;

public class NesoClientTests
{
    private const string RegionalJson = """
    {"data":[
      {"from":"2026-12-03T11:30Z","to":"2026-12-03T12:00Z","regions":[
        {"regionid":1,"dnoregion":"Scottish Hydro","shortname":"North Scotland","intensity":{"forecast":0,"index":"very low"},"generationmix":[]},
        {"regionid":13,"dnoregion":"UKPN London","shortname":"London","intensity":{"forecast":245,"index":"very high"},"generationmix":[]}]},
      {"from":"2026-12-03T12:00Z","to":"2026-12-03T12:30Z","regions":[
        {"regionid":1,"dnoregion":"Scottish Hydro","shortname":"North Scotland","intensity":{"forecast":5,"index":"very low"},"generationmix":[]},
        {"regionid":13,"dnoregion":"UKPN London","shortname":"London","intensity":{"forecast":250,"index":"very high"},"generationmix":[]}]}
    ]}
    """;

    private const string NationalJson = """
    {"data":[
      {"from":"2026-12-02T23:30Z","to":"2026-12-03T00:00Z","intensity":{"forecast":115,"actual":104,"index":"moderate"}},
      {"from":"2026-12-03T00:00Z","to":"2026-12-03T00:30Z","intensity":{"forecast":106,"actual":null,"index":"moderate"}}
    ]}
    """;

    [Fact]
    public async Task GetRegionalForecasts_ParsesEveryRegionAndPeriod()
    {
        var (client, _) = Build(HttpStatusCode.OK, RegionalJson);

        var points = await client.GetRegionalForecastsAsync(DateTimeOffset.Parse("2026-12-03T12:00:00Z"));

        Assert.Equal(4, points.Count);
        var london = points.Single(p => p.RegionId == 13 && p.PeriodStart == DateTimeOffset.Parse("2026-12-03T12:00:00Z"));
        Assert.Equal(250, london.ForecastGco2PerKwh);
        Assert.Equal("very high", london.IndexLabel);
    }

    [Fact]
    public async Task GetRegionalForecasts_RequestsTheFortyEightHourEndpoint()
    {
        var (client, handler) = Build(HttpStatusCode.OK, RegionalJson);

        await client.GetRegionalForecastsAsync(DateTimeOffset.Parse("2026-12-03T12:00:00Z"));

        Assert.Equal("/regional/intensity/2026-12-03T12:00Z/fw48h", handler.LastRequest!.RequestUri!.AbsolutePath);
    }

    [Fact]
    public async Task GetNational_ParsesForecastAndMissingActual()
    {
        var (client, handler) = Build(HttpStatusCode.OK, NationalJson);

        var points = await client.GetNationalAsync(
            DateTimeOffset.Parse("2026-12-02T23:30:00Z"),
            DateTimeOffset.Parse("2026-12-03T00:30:00Z"));

        Assert.Equal(2, points.Count);
        Assert.Equal(104, points[0].ActualGco2PerKwh);
        Assert.Null(points[1].ActualGco2PerKwh);
        Assert.Equal(106, points[1].ForecastGco2PerKwh);
        Assert.Equal("/intensity/2026-12-02T23:30Z/2026-12-03T00:30Z", handler.LastRequest!.RequestUri!.AbsolutePath);
    }

    [Fact]
    public async Task NonSuccessStatus_ThrowsWithTheStatusCode()
    {
        var (client, _) = Build(HttpStatusCode.ServiceUnavailable, "{}");

        var ex = await Assert.ThrowsAsync<NesoApiException>(
            () => client.GetRegionalForecastsAsync(DateTimeOffset.Parse("2026-12-03T12:00:00Z")));

        Assert.Equal(HttpStatusCode.ServiceUnavailable, ex.StatusCode);
    }

    private static (NesoClient Client, StubHandler Handler) Build(HttpStatusCode status, string json)
    {
        var handler = new StubHandler(status, json);
        var http = new HttpClient(handler) { BaseAddress = new Uri("https://api.carbonintensity.org.uk") };
        return (new NesoClient(http), handler);
    }

    private sealed class StubHandler(HttpStatusCode status, string json) : HttpMessageHandler
    {
        public HttpRequestMessage? LastRequest { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequest = request;
            return Task.FromResult(new HttpResponseMessage(status)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            });
        }
    }
}
