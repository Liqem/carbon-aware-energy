namespace CarbonAware.Infrastructure.Neso;

/// <summary>One regional forecast value for one half hour, as returned by the API.</summary>
public sealed record RegionalForecastPoint(int RegionId, DateTimeOffset PeriodStart, int ForecastGco2PerKwh, string IndexLabel);

/// <summary>One national value for one half hour. Actual is null until the API publishes it.</summary>
public sealed record NationalPoint(DateTimeOffset PeriodStart, int? ForecastGco2PerKwh, int? ActualGco2PerKwh);

/// <summary>
/// Reads carbon intensity data from the NESO API. An interface so ingestion can be tested
/// without the network.
/// </summary>
public interface INesoClient
{
    /// <summary>Gets the 48 hour forecast for every region in a single request.</summary>
    /// <param name="from">Start of the window. The API aligns it to the half hour.</param>
    /// <param name="ct">Cancellation token.</param>
    Task<IReadOnlyList<RegionalForecastPoint>> GetRegionalForecastsAsync(DateTimeOffset from, CancellationToken ct = default);

    /// <summary>Gets national forecast and actual values between two instants (the API allows up to 14 days).</summary>
    /// <param name="from">Start of the window.</param>
    /// <param name="to">End of the window.</param>
    /// <param name="ct">Cancellation token.</param>
    Task<IReadOnlyList<NationalPoint>> GetNationalAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken ct = default);
}
