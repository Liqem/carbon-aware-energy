namespace CarbonAware.Domain;

/// <summary>Forecast carbon intensity for one half-hour period.</summary>
/// <param name="PeriodStart">Start of the half hour (UTC).</param>
/// <param name="Gco2PerKwh">Forecast intensity in grams of CO2 per kWh.</param>
public sealed record ForecastPoint(DateTimeOffset PeriodStart, int Gco2PerKwh);

/// <summary>The recommended time window and what it saves compared with starting immediately.</summary>
/// <param name="Start">When to start.</param>
/// <param name="End">When the task finishes.</param>
/// <param name="AverageGco2PerKwh">Mean forecast intensity across the recommended window.</param>
/// <param name="RunNowAverageGco2PerKwh">Mean forecast intensity if the task started at the earliest possible time.</param>
/// <param name="SavingPercent">Percentage reduction against running now. Never negative.</param>
public sealed record WindowRecommendation(
    DateTimeOffset Start,
    DateTimeOffset End,
    double AverageGco2PerKwh,
    double RunNowAverageGco2PerKwh,
    double SavingPercent);

/// <summary>
/// Finds the lowest-carbon time to run a task of a given length. A pure function with no database or
/// clock, which is why it can be tested exhaustively with plain lists.
/// </summary>
public static class BestWindowFinder
{
    private const int PeriodMinutes = 30;

    /// <summary>
    /// Returns the contiguous run of periods with the lowest average intensity that starts no earlier
    /// than <paramref name="notBefore"/> and finishes no later than <paramref name="deadline"/>.
    /// </summary>
    /// <param name="forecast">Forecast points, in any order. Missing periods are allowed.</param>
    /// <param name="notBefore">Earliest allowed start. Callers pass the start of the current half hour so "now" counts.</param>
    /// <param name="deadline">The task must finish by this instant.</param>
    /// <param name="durationMinutes">Task length. Rounded up to whole half hours, because the forecast has no finer resolution.</param>
    /// <returns>The recommendation, or null when no complete window exists in the data.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Duration is zero or negative.</exception>
    public static WindowRecommendation? Find(
        IReadOnlyCollection<ForecastPoint> forecast,
        DateTimeOffset notBefore,
        DateTimeOffset deadline,
        int durationMinutes)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(durationMinutes, 0);

        var periodsNeeded = (durationMinutes + PeriodMinutes - 1) / PeriodMinutes;
        var length = TimeSpan.FromMinutes(periodsNeeded * PeriodMinutes);
        var byStart = forecast.ToDictionary(p => p.PeriodStart, p => p.Gco2PerKwh);

        double? runNow = null;
        DateTimeOffset? bestStart = null;
        var bestAverage = double.MaxValue;

        foreach (var start in byStart.Keys.Where(s => s >= notBefore).Order())
        {
            if (start + length > deadline)
            {
                break; // starts are sorted, so every later window also finishes too late
            }

            var average = AverageOrNull(byStart, start, periodsNeeded);
            if (average is null)
            {
                continue; // a gap in the forecast: this window is not fully known
            }

            runNow ??= average; // the first complete window is what "start immediately" would give

            // Strictly less-than keeps the earliest window on a tie, since waiting has a cost for the user.
            if (average < bestAverage)
            {
                bestAverage = average.Value;
                bestStart = start;
            }
        }

        if (bestStart is null || runNow is null)
        {
            return null;
        }

        var saving = runNow.Value > 0 ? (runNow.Value - bestAverage) / runNow.Value * 100 : 0;
        return new WindowRecommendation(bestStart.Value, bestStart.Value + length, bestAverage, runNow.Value, saving);
    }

    private static double? AverageOrNull(Dictionary<DateTimeOffset, int> byStart, DateTimeOffset start, int periods)
    {
        var sum = 0;
        for (var i = 0; i < periods; i++)
        {
            if (!byStart.TryGetValue(start.AddMinutes(PeriodMinutes * i), out var value))
            {
                return null;
            }

            sum += value;
        }

        return (double)sum / periods;
    }
}
