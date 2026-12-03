using System.Net;
using CarbonAware.TestSupport;

namespace CarbonAware.Api.Tests;

/// <summary>
/// The API also serves the built Angular app, so the browser sees one origin (ADR 0005, ADR 0007).
/// These tests use a throwaway folder as the web root, so they do not depend on a front end build.
/// </summary>
public class SpaHostingTests : IClassFixture<SqlServerFixture>, IDisposable
{
    private const string IndexHtml = "<!doctype html><title>spa-marker</title>";

    private readonly string _webRoot = Directory.CreateTempSubdirectory("carbonaware-web-").FullName;
    private readonly ApiFactory _factory;
    private readonly HttpClient _client;

    public SpaHostingTests(SqlServerFixture db)
    {
        File.WriteAllText(Path.Combine(_webRoot, "index.html"), IndexHtml);
        File.WriteAllText(Path.Combine(_webRoot, "app.js"), "console.log('hi');");
        _factory = new ApiFactory(db, webRoot: _webRoot);
        _client = _factory.CreateClient();
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
        Directory.Delete(_webRoot, recursive: true);
    }

    [Fact]
    public async Task The_root_url_serves_the_app()
    {
        var body = await _client.GetStringAsync("/");

        Assert.Contains("spa-marker", body);
    }

    [Theory]
    [InlineData("/planner")]
    [InlineData("/accuracy")]
    public async Task Client_side_routes_fall_back_to_the_app_so_a_refresh_does_not_404(string path)
    {
        var response = await _client.GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("spa-marker", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Real_files_are_served_as_themselves()
    {
        var response = await _client.GetAsync("/app.js");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.DoesNotContain("spa-marker", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Unknown_api_paths_stay_404_instead_of_returning_the_app()
    {
        var response = await _client.GetAsync("/api/does-not-exist");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.DoesNotContain("spa-marker", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Api_routes_still_return_json()
    {
        var response = await _client.GetAsync("/api/regions");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Health_and_swagger_are_not_swallowed_by_the_fallback()
    {
        var health = await _client.GetAsync("/health");
        var swagger = await _client.GetAsync("/swagger/v1/swagger.json");

        Assert.NotEqual("text/html", health.Content.Headers.ContentType?.MediaType);
        Assert.Equal("application/json", swagger.Content.Headers.ContentType?.MediaType);
    }
}
