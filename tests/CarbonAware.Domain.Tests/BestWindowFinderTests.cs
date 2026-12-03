using CarbonAware.Domain;

namespace CarbonAware.Domain.Tests;

public class BestWindowFinderTests
{
    private static readonly DateTimeOffset T0 = DateTimeOffset.Parse("2026-12-03T12:00:00Z");

    [Fact]
    public void Find_PicksTheWindowWithTheLowestAverage()
    {
        var forecast = Series(300, 200, 100, 100, 250);

        var result = BestWindowFinder.Find(forecast, T0, T0.AddHours(3), durationMinutes: 60);

        Assert.NotNull(result);
        Assert.Equal(T0.AddMinutes(60), result.Start);
        Assert.Equal(T0.AddMinutes(120), result.End);
        Assert.Equal(100, result.AverageGco2PerKwh);
        Assert.Equal(250, result.RunNowAverageGco2PerKwh);
        Assert.Equal(60, result.SavingPercent, precision: 6);
    }

    [Fact]
    public void Find_RoundsDurationUpToWholeHalfHours()
    {
        // 45 minutes needs two 30 minute periods, so the window is 60 minutes long.
        var result = BestWindowFinder.Find(Series(100, 100, 100), T0, T0.AddHours(2), durationMinutes: 45);

        Assert.NotNull(result);
        Assert.Equal(TimeSpan.FromMinutes(60), result.End - result.Start);
    }

    [Fact]
    public void Find_IgnoresWindowsThatFinishAfterTheDeadline()
    {
        var forecast = Series(300, 300, 300, 10, 10);

        var result = BestWindowFinder.Find(forecast, T0, deadline: T0.AddMinutes(90), durationMinutes: 30);

        Assert.NotNull(result);
        Assert.Equal(300, result.AverageGco2PerKwh); // the cheap periods finish after 14:00 + 30
    }

    [Fact]
    public void Find_IgnoresWindowsThatStartBeforeNotBefore()
    {
        var forecast = Series(10, 300, 300);

        var result = BestWindowFinder.Find(forecast, notBefore: T0.AddMinutes(30), T0.AddHours(3), durationMinutes: 30);

        Assert.NotNull(result);
        Assert.Equal(T0.AddMinutes(30), result.Start);
    }

    [Fact]
    public void Find_PrefersTheEarliestWindowOnATie()
    {
        var result = BestWindowFinder.Find(Series(200, 100, 100, 100), T0, T0.AddHours(3), durationMinutes: 30);

        Assert.NotNull(result);
        Assert.Equal(T0.AddMinutes(30), result.Start);
    }

    [Fact]
    public void Find_DoesNotSpanAGapInTheForecast()
    {
        // The 12:30 period is missing, so two cheap periods either side of it are not contiguous.
        var forecast = new List<ForecastPoint>
        {
            new(T0, 10),
            new(T0.AddMinutes(60), 10),
            new(T0.AddMinutes(90), 300),
        };

        var result = BestWindowFinder.Find(forecast, T0, T0.AddHours(3), durationMinutes: 60);

        Assert.NotNull(result);
        Assert.Equal(T0.AddMinutes(60), result.Start);
        Assert.Equal(155, result.AverageGco2PerKwh);
    }

    [Fact]
    public void Find_ReturnsNullWhenNoWindowFits()
    {
        Assert.Null(BestWindowFinder.Find(Series(100, 100), T0, T0.AddHours(3), durationMinutes: 120));
        Assert.Null(BestWindowFinder.Find(Series(100, 100, 100), T0, deadline: T0.AddMinutes(20), durationMinutes: 30));
        Assert.Null(BestWindowFinder.Find([], T0, T0.AddHours(3), durationMinutes: 30));
    }

    [Fact]
    public void Find_ReportsZeroSavingWhenRunningNowIsAlreadyBest()
    {
        var result = BestWindowFinder.Find(Series(50, 100, 200), T0, T0.AddHours(3), durationMinutes: 30);

        Assert.NotNull(result);
        Assert.Equal(T0, result.Start);
        Assert.Equal(0, result.SavingPercent);
    }

    [Fact]
    public void Find_DoesNotDivideByZeroWhenRunNowIsZeroCarbon()
    {
        var result = BestWindowFinder.Find(Series(0, 0, 50), T0, T0.AddHours(3), durationMinutes: 30);

        Assert.NotNull(result);
        Assert.Equal(0, result.SavingPercent);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-30)]
    public void Find_RejectsANonPositiveDuration(int minutes)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => BestWindowFinder.Find(Series(100), T0, T0.AddHours(1), minutes));
    }

    private static List<ForecastPoint> Series(params int[] values) =>
        values.Select((v, i) => new ForecastPoint(T0.AddMinutes(30 * i), v)).ToList();
}
