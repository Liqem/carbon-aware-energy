namespace CarbonAware.Domain;

/// <summary>
/// A Great Britain electricity region as defined by the Carbon Intensity API (ids 1 to 18).
/// </summary>
public class Region
{
    /// <summary>The API's own region id. Not database generated, so it stays stable across environments.</summary>
    public int Id { get; set; }

    /// <summary>The API's short name, for example "London". The API also has a long distributor name, which we do not need.</summary>
    public string ShortName { get; set; } = "";
}
