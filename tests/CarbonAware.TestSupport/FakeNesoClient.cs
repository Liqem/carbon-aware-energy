using CarbonAware.Infrastructure.Neso;

namespace CarbonAware.TestSupport;

/// <summary>Hand-written fake of the NESO client, so tests never touch the network.</summary>
public sealed class FakeNesoClient : INesoClient
{
    /// <summary>What the next regional call returns.</summary>
    public List<RegionalForecastPoint> Regional { get; set; } = [];

    /// <summary>What the next national call returns.</summary>
    public List<NationalPoint> National { get; set; } = [];

    /// <inheritdoc />
    public Task<IReadOnlyList<RegionalForecastPoint>> GetRegionalForecastsAsync(DateTimeOffset from, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<RegionalForecastPoint>>(Regional);

    /// <inheritdoc />
    public Task<IReadOnlyList<NationalPoint>> GetNationalAsync(DateTimeOffset from, DateTimeOffset to, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<NationalPoint>>(National);
}
