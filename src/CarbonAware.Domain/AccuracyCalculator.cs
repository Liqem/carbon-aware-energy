namespace CarbonAware.Domain;

/// <summary>Region ids with special meaning in the Carbon Intensity API.</summary>
public static class RegionIds
{
    /// <summary>
    /// Great Britain as a whole. Its forecast is the closest regional series to the national one
    /// (within a few gCO2/kWh in a check on stored data), so it is used as "the national forecast"
    /// when comparing against national actuals.
    /// </summary>
    public const int Gb = 18;
}

/// <summary>A forecast and the value it is being judged against.</summary>
/// <param name="LeadMinutes">How far ahead the forecast was made.</param>
/// <param name="Forecast">The forecast, in gCO2/kWh.</param>
/// <param name="Reference">The measured value (accuracy) or the near-term forecast (revision), in gCO2/kWh.</param>
public readonly record struct ForecastPair(int LeadMinutes, double Forecast, double Reference);

/// <summary>Error statistics for a set of pairs. Metrics are null when they cannot be computed.</summary>
/// <param name="SampleSize">Number of pairs.</param>
/// <param name="MeanAbsoluteError">Average size of the error in gCO2/kWh.</param>
/// <param name="MeanAbsolutePercentError">Average error as a percentage of the reference.</param>
public sealed record AccuracySummary(int SampleSize, double? MeanAbsoluteError, double? MeanAbsolutePercentError);

/// <summary>Error statistics for forecasts made a certain time ahead.</summary>
/// <param name="Label">Readable range, such as "3-6 h".</param>
/// <param name="FromLeadMinutes">Start of the range, inclusive.</param>
/// <param name="ToLeadMinutes">End of the range, exclusive (inclusive for the last bucket).</param>
/// <param name="Summary">The statistics.</param>
public sealed record AccuracyBucket(string Label, int FromLeadMinutes, int ToLeadMinutes, AccuracySummary Summary);

/// <summary>
/// Pure error maths for forecast accuracy. No database, so it can be tested with plain numbers.
/// </summary>
public static class AccuracyCalculator
{
    private static readonly (string Label, int From, int To)[] Buckets =
    [
        ("0-1 h", 0, 60),
        ("1-3 h", 60, 180),
        ("3-6 h", 180, 360),
        ("6-12 h", 360, 720),
        ("12-24 h", 720, 1440),
        ("24-48 h", 1440, 2880),
    ];

    /// <summary>Computes mean absolute error and mean absolute percentage error over all pairs.</summary>
    /// <remarks>
    /// A percentage of a zero reference is undefined, so such pairs are left out of the percentage
    /// but kept in the absolute error. Returning null, not 0, when there is no data stops a page
    /// from showing a perfect score for a forecast nobody has measured.
    /// </remarks>
    /// <param name="pairs">Forecast and reference values.</param>
    public static AccuracySummary Summarise(IEnumerable<ForecastPair> pairs)
    {
        var list = pairs.ToList();
        if (list.Count == 0)
        {
            return new AccuracySummary(0, null, null);
        }

        var mae = list.Average(p => Math.Abs(p.Forecast - p.Reference));
        var percentable = list.Where(p => p.Reference > 0).ToList();
        double? mape = percentable.Count == 0
            ? null
            : percentable.Average(p => Math.Abs(p.Forecast - p.Reference) / p.Reference * 100);

        return new AccuracySummary(list.Count, mae, mape);
    }

    /// <summary>
    /// Splits pairs into lead-time buckets and summarises each. Always returns every bucket, even
    /// empty ones, so a page can show where data is still missing.
    /// </summary>
    /// <param name="pairs">Pairs with lead times. Negative or beyond-horizon leads are ignored.</param>
    public static IReadOnlyList<AccuracyBucket> ByLeadBucket(IEnumerable<ForecastPair> pairs)
    {
        var list = pairs.ToList();
        var lastIndex = Buckets.Length - 1;

        return Buckets
            .Select((b, i) => new AccuracyBucket(
                b.Label,
                b.From,
                b.To,
                Summarise(list.Where(p => p.LeadMinutes >= b.From && (p.LeadMinutes < b.To || (i == lastIndex && p.LeadMinutes == b.To))))))
            .ToList();
    }
}
