using CarbonAware.Domain;

namespace CarbonAware.Domain.Tests;

public class ForecastSlotTests
{
    [Theory]
    [InlineData("2026-12-03T12:00:00Z", "2026-12-03T12:00:00Z")]
    [InlineData("2026-12-03T12:14:59Z", "2026-12-03T12:00:00Z")]
    [InlineData("2026-12-03T12:30:00Z", "2026-12-03T12:30:00Z")]
    [InlineData("2026-12-03T12:59:59Z", "2026-12-03T12:30:00Z")]
    public void Floor_RoundsDownToTheHalfHour(string input, string expected)
    {
        var result = ForecastSlot.Floor(DateTimeOffset.Parse(input));

        Assert.Equal(DateTimeOffset.Parse(expected), result);
    }

    [Fact]
    public void Floor_DropsSecondsAndMilliseconds()
    {
        var input = new DateTimeOffset(2026, 12, 3, 12, 10, 42, 345, TimeSpan.Zero);

        var result = ForecastSlot.Floor(input);

        Assert.Equal(0, result.Second);
        Assert.Equal(0, result.Millisecond);
    }

    [Fact]
    public void Floor_ConvertsLocalOffsetsToUtc()
    {
        // 13:10 in UTC+1 is 12:10 UTC, so the slot is 12:00 UTC.
        var input = new DateTimeOffset(2026, 6, 3, 13, 10, 0, TimeSpan.FromHours(1));

        var result = ForecastSlot.Floor(input);

        Assert.Equal(TimeSpan.Zero, result.Offset);
        Assert.Equal(new DateTimeOffset(2026, 6, 3, 12, 0, 0, TimeSpan.Zero), result);
    }

    [Fact]
    public void LeadMinutes_IsPositiveForFuturePeriods()
    {
        var slot = DateTimeOffset.Parse("2026-12-03T12:00:00Z");
        var period = DateTimeOffset.Parse("2026-12-03T14:00:00Z");

        Assert.Equal(120, ForecastSlot.LeadMinutes(period, slot));
    }

    [Fact]
    public void LeadMinutes_IsNegativeForThePeriodAlreadyUnderway()
    {
        // The API's first period starts before the fetch slot, so the sign matters.
        var slot = DateTimeOffset.Parse("2026-12-03T12:00:00Z");
        var period = DateTimeOffset.Parse("2026-12-03T11:30:00Z");

        Assert.Equal(-30, ForecastSlot.LeadMinutes(period, slot));
    }
}
