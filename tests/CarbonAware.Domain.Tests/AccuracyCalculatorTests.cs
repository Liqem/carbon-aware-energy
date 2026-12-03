using CarbonAware.Domain;

namespace CarbonAware.Domain.Tests;

public class AccuracyCalculatorTests
{
    [Fact]
    public void Summarise_ComputesMeanAbsoluteErrorAndPercentageError()
    {
        var pairs = new[] { new ForecastPair(30, 110, 100), new ForecastPair(45, 80, 100) };

        var result = AccuracyCalculator.Summarise(pairs);

        Assert.Equal(2, result.SampleSize);
        Assert.Equal(15, result.MeanAbsoluteError);
        Assert.Equal(15, result.MeanAbsolutePercentError);
    }

    [Fact]
    public void Summarise_KeepsZeroReferencesInTheErrorButOutOfThePercentage()
    {
        // A percentage of zero is undefined. Dropping the pair from MAPE only, not from MAE, keeps both honest.
        var pairs = new[] { new ForecastPair(30, 10, 0), new ForecastPair(30, 120, 100) };

        var result = AccuracyCalculator.Summarise(pairs);

        Assert.Equal(2, result.SampleSize);
        Assert.Equal(15, result.MeanAbsoluteError); // (10 + 20) / 2
        Assert.Equal(20, result.MeanAbsolutePercentError); // only the second pair: 20 / 100
    }

    [Fact]
    public void Summarise_ReportsNothingRatherThanZeroWhenThereIsNoData()
    {
        var result = AccuracyCalculator.Summarise([]);

        Assert.Equal(0, result.SampleSize);
        Assert.Null(result.MeanAbsoluteError);
        Assert.Null(result.MeanAbsolutePercentError);
    }

    [Fact]
    public void Summarise_HasNoPercentageWhenEveryReferenceIsZero()
    {
        var result = AccuracyCalculator.Summarise([new ForecastPair(30, 5, 0)]);

        Assert.Equal(5, result.MeanAbsoluteError);
        Assert.Null(result.MeanAbsolutePercentError);
    }

    [Theory]
    [InlineData(0, "0-1 h")]
    [InlineData(59, "0-1 h")]
    [InlineData(60, "1-3 h")]
    [InlineData(179, "1-3 h")]
    [InlineData(180, "3-6 h")]
    [InlineData(360, "6-12 h")]
    [InlineData(720, "12-24 h")]
    [InlineData(1439, "12-24 h")]
    [InlineData(1440, "24-48 h")]
    [InlineData(2880, "24-48 h")]
    public void ByLeadBucket_PlacesEachLeadTimeInItsBucket(int leadMinutes, string expectedLabel)
    {
        var buckets = AccuracyCalculator.ByLeadBucket([new ForecastPair(leadMinutes, 100, 100)]);

        Assert.Equal(expectedLabel, buckets.Single(b => b.Summary.SampleSize == 1).Label);
    }

    [Theory]
    [InlineData(-30)]
    [InlineData(2881)]
    public void ByLeadBucket_IgnoresLeadTimesOutsideTheForecastHorizon(int leadMinutes)
    {
        // A negative lead means the period had already begun when the forecast was fetched: not a forecast of the future.
        var buckets = AccuracyCalculator.ByLeadBucket([new ForecastPair(leadMinutes, 100, 100)]);

        Assert.All(buckets, b => Assert.Equal(0, b.Summary.SampleSize));
    }

    [Fact]
    public void ByLeadBucket_AlwaysReturnsEverySixBucketsInOrder()
    {
        var buckets = AccuracyCalculator.ByLeadBucket([]);

        Assert.Equal(["0-1 h", "1-3 h", "3-6 h", "6-12 h", "12-24 h", "24-48 h"], buckets.Select(b => b.Label).ToArray());
        Assert.Equal(0, buckets[0].FromLeadMinutes);
        Assert.Equal(60, buckets[0].ToLeadMinutes);
    }

    [Fact]
    public void ByLeadBucket_ErrorGrowsWithLeadTimeInATypicalSample()
    {
        var pairs = new[]
        {
            new ForecastPair(30, 102, 100),
            new ForecastPair(30, 98, 100),
            new ForecastPair(1000, 130, 100),
            new ForecastPair(1000, 70, 100),
        };

        var buckets = AccuracyCalculator.ByLeadBucket(pairs);

        Assert.Equal(2, buckets.Single(b => b.Label == "0-1 h").Summary.MeanAbsoluteError);
        Assert.Equal(30, buckets.Single(b => b.Label == "12-24 h").Summary.MeanAbsoluteError);
    }
}
