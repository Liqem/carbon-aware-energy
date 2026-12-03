namespace CarbonAware.Domain;

/// <summary>
/// Time arithmetic for the half-hour grid that the Carbon Intensity API uses.
/// </summary>
/// <remarks>
/// A "slot" is the half hour in which we fetched data. Grouping fetches by slot (instead of by the
/// exact second) is what makes ingestion idempotent: a retry a few minutes later lands in the
/// same slot and is recognised as already stored.
/// </remarks>
public static class ForecastSlot
{
    private const int SlotMinutes = 30;

    /// <summary>Rounds an instant down to the start of its half-hour slot, expressed in UTC.</summary>
    /// <param name="instant">Any instant. Its offset is ignored, only the UTC moment matters.</param>
    public static DateTimeOffset Floor(DateTimeOffset instant)
    {
        var utc = instant.UtcDateTime;
        var minute = utc.Minute - (utc.Minute % SlotMinutes);
        return new DateTimeOffset(utc.Year, utc.Month, utc.Day, utc.Hour, minute, 0, TimeSpan.Zero);
    }

    /// <summary>
    /// Minutes between the fetch slot and the start of the forecast period.
    /// Negative when the period had already started, which is true of the API's first period.
    /// </summary>
    /// <param name="periodStart">Start of the half hour being forecast.</param>
    /// <param name="slot">The fetch slot, as returned by <see cref="Floor"/>.</param>
    public static int LeadMinutes(DateTimeOffset periodStart, DateTimeOffset slot) =>
        (int)(periodStart - slot).TotalMinutes;
}
