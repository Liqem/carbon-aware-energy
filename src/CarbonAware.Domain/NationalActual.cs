namespace CarbonAware.Domain;

/// <summary>
/// The national (GB) forecast and measured value for one half hour.
/// </summary>
/// <remarks>
/// Unlike <see cref="ForecastSnapshot"/> this row is updated in place: the actual value is published
/// after the period ends, so the same row is first stored without it and filled in later.
/// Only the national series has actuals (see docs/api-spike.md).
/// </remarks>
public class NationalActual
{
    /// <summary>Start of the half hour (UTC). This is the primary key.</summary>
    public DateTimeOffset PeriodStart { get; set; }

    /// <summary>The API's own national forecast, in gCO2/kWh. Null if the API omitted it.</summary>
    public int? ForecastGco2PerKwh { get; set; }

    /// <summary>Measured intensity in gCO2/kWh. Null until the API publishes it.</summary>
    public int? ActualGco2PerKwh { get; set; }
}
