using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace CarbonAware.Infrastructure.Neso;

/// <summary>
/// Typed HttpClient for the NESO Carbon Intensity API. Registered through
/// <c>AddHttpClient</c> so the base address and resilience policies live in one place.
/// </summary>
public sealed class NesoClient(HttpClient http) : INesoClient
{
    // The API wants timestamps like 2026-12-03T12:00Z: minutes precision, literal Z.
    private const string TimestampFormat = "yyyy-MM-dd'T'HH:mm'Z'";

    /// <inheritdoc />
    public async Task<IReadOnlyList<RegionalForecastPoint>> GetRegionalForecastsAsync(DateTimeOffset from, CancellationToken ct = default)
    {
        var body = await GetAsync<RegionalResponse>($"regional/intensity/{Format(from)}/fw48h", ct);

        return body.Data
            .SelectMany(period => period.Regions.Select(region => new RegionalForecastPoint(
                region.RegionId,
                ParseTimestamp(period.From),
                region.Intensity.Forecast ?? 0,
                region.Intensity.Index ?? "")))
            .ToList();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<NationalPoint>> GetNationalAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken ct = default)
    {
        var body = await GetAsync<NationalResponse>($"intensity/{Format(from)}/{Format(to)}", ct);

        return body.Data
            .Select(period => new NationalPoint(ParseTimestamp(period.From), period.Intensity.Forecast, period.Intensity.Actual))
            .ToList();
    }

    private async Task<T> GetAsync<T>(string path, CancellationToken ct)
    {
        using var response = await http.GetAsync(path, ct);
        if (!response.IsSuccessStatusCode)
        {
            throw new NesoApiException(response.StatusCode, path);
        }

        return await response.Content.ReadFromJsonAsync<T>(ct)
            ?? throw new InvalidOperationException($"NESO API returned an empty body for {path}");
    }

    private static string Format(DateTimeOffset instant) =>
        instant.UtcDateTime.ToString(TimestampFormat, CultureInfo.InvariantCulture);

    // AdjustToUniversal: the API always speaks UTC, so we never want a local offset leaking in.
    private static DateTimeOffset ParseTimestamp(string value) =>
        DateTimeOffset.Parse(value, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal);

    // Wire format types. Private on purpose: the rest of the app only sees the records in INesoClient.
    private sealed record RegionalResponse([property: JsonPropertyName("data")] List<RegionalPeriod> Data);
    private sealed record RegionalPeriod(
        [property: JsonPropertyName("from")] string From,
        [property: JsonPropertyName("regions")] List<RegionalEntry> Regions);
    private sealed record RegionalEntry(
        [property: JsonPropertyName("regionid")] int RegionId,
        [property: JsonPropertyName("intensity")] Intensity Intensity);
    private sealed record NationalResponse([property: JsonPropertyName("data")] List<NationalEntry> Data);
    private sealed record NationalEntry(
        [property: JsonPropertyName("from")] string From,
        [property: JsonPropertyName("intensity")] Intensity Intensity);
    private sealed record Intensity(
        [property: JsonPropertyName("forecast")] int? Forecast,
        [property: JsonPropertyName("actual")] int? Actual,
        [property: JsonPropertyName("index")] string? Index);
}
