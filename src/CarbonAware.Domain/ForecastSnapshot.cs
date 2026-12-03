namespace CarbonAware.Domain;

/// <summary>
/// One regional forecast for one half-hour period, as the API reported it at one fetch.
/// </summary>
/// <remarks>
/// Rows are never updated. The same period is forecast many times as it approaches, and keeping
/// every version is what lets us compare a forecast made 24 hours ahead with a later one.
/// </remarks>
public class ForecastSnapshot
{
    /// <summary>Surrogate key.</summary>
    public long Id { get; set; }

    /// <summary>Region this forecast is for.</summary>
    public int RegionId { get; set; }

    /// <summary>Navigation to the region.</summary>
    public Region? Region { get; set; }

    /// <summary>Half-hour slot of the fetch. Part of the uniqueness key that makes ingestion idempotent.</summary>
    public DateTimeOffset FetchSlot { get; set; }

    /// <summary>The exact time the fetch ran. Kept for auditing, not used for grouping.</summary>
    public DateTimeOffset FetchedAt { get; set; }

    /// <summary>Start of the half hour being forecast (UTC).</summary>
    public DateTimeOffset PeriodStart { get; set; }

    /// <summary>Minutes from <see cref="FetchSlot"/> to <see cref="PeriodStart"/>. See <see cref="ForecastSlot.LeadMinutes"/>.</summary>
    public int LeadMinutes { get; set; }

    /// <summary>Forecast carbon intensity in grams of CO2 per kWh.</summary>
    public int ForecastGco2PerKwh { get; set; }

    /// <summary>The API's band label, such as "low" or "very high".</summary>
    public string IndexLabel { get; set; } = "";
}
