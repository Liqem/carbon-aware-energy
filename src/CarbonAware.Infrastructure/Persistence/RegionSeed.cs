using CarbonAware.Domain;

namespace CarbonAware.Infrastructure.Persistence;

/// <summary>
/// The 18 regions the API defines, verified in docs/api-spike.md. Seeded rather than fetched so the
/// foreign keys always resolve, even if the API is down on first run.
/// </summary>
internal static class RegionSeed
{
    public static readonly Region[] All =
    [
        new() { Id = 1, ShortName = "North Scotland" },
        new() { Id = 2, ShortName = "South Scotland" },
        new() { Id = 3, ShortName = "North West England" },
        new() { Id = 4, ShortName = "North East England" },
        new() { Id = 5, ShortName = "Yorkshire" },
        new() { Id = 6, ShortName = "North Wales & Merseyside" },
        new() { Id = 7, ShortName = "South Wales" },
        new() { Id = 8, ShortName = "West Midlands" },
        new() { Id = 9, ShortName = "East Midlands" },
        new() { Id = 10, ShortName = "East England" },
        new() { Id = 11, ShortName = "South West England" },
        new() { Id = 12, ShortName = "South England" },
        new() { Id = 13, ShortName = "London" },
        new() { Id = 14, ShortName = "South East England" },
        new() { Id = 15, ShortName = "England" },
        new() { Id = 16, ShortName = "Scotland" },
        new() { Id = 17, ShortName = "Wales" },
        new() { Id = 18, ShortName = "GB" },
    ];
}
