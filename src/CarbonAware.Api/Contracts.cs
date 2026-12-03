namespace CarbonAware.Api.Contracts;

/// <summary>A region a user can pick.</summary>
/// <param name="Id">Region id used in other endpoints.</param>
/// <param name="Name">Display name.</param>
public sealed record RegionDto(int Id, string Name);

/// <summary>One forecast value.</summary>
/// <param name="PeriodStart">Start of the half hour (UTC).</param>
/// <param name="Gco2PerKwh">Forecast carbon intensity in grams of CO2 per kWh.</param>
/// <param name="Index">Band label from the data provider, such as "low" or "very high".</param>
public sealed record ForecastPointDto(DateTimeOffset PeriodStart, int Gco2PerKwh, string Index);

/// <summary>A region's forecast.</summary>
/// <param name="RegionId">Region id.</param>
/// <param name="ForecastIssuedAt">When this forecast was fetched. Tells the user how fresh it is.</param>
/// <param name="Points">Half-hourly values in time order.</param>
public sealed record ForecastResponse(int RegionId, DateTimeOffset ForecastIssuedAt, IReadOnlyList<ForecastPointDto> Points);

/// <summary>The best time to run a task.</summary>
/// <param name="RegionId">Region id.</param>
/// <param name="ForecastIssuedAt">When the forecast used was fetched.</param>
/// <param name="Start">Recommended start (UTC).</param>
/// <param name="End">When the task would finish (UTC).</param>
/// <param name="AverageGco2PerKwh">Average forecast intensity during the recommended window.</param>
/// <param name="RunNowAverageGco2PerKwh">Average forecast intensity if started immediately.</param>
/// <param name="SavingPercent">Percentage saved against starting now. Zero if now is already best.</param>
/// <param name="EnergyKwh">Energy used, only when a power rating was supplied.</param>
/// <param name="GramsCo2Saved">Grams of CO2 saved against starting now, only when a power rating was supplied.</param>
public sealed record RecommendationResponse(
    int RegionId,
    DateTimeOffset ForecastIssuedAt,
    DateTimeOffset Start,
    DateTimeOffset End,
    double AverageGco2PerKwh,
    double RunNowAverageGco2PerKwh,
    double SavingPercent,
    double? EnergyKwh,
    double? GramsCo2Saved);

/// <summary>Error statistics for one group of forecasts.</summary>
/// <param name="SampleSize">How many forecast and reference pairs this is based on. 0 means no data yet.</param>
/// <param name="MeanAbsoluteErrorGco2PerKwh">Average size of the error, in gCO2/kWh. Null when there is no data.</param>
/// <param name="MeanAbsolutePercentError">Average error as a percentage of the reference value. Null when it cannot be computed.</param>
public sealed record AccuracySummaryDto(int SampleSize, double? MeanAbsoluteErrorGco2PerKwh, double? MeanAbsolutePercentError);

/// <summary>Error statistics for forecasts made a given time ahead.</summary>
/// <param name="Label">Readable range, such as "3-6 h".</param>
/// <param name="FromLeadMinutes">Start of the range in minutes ahead, inclusive.</param>
/// <param name="ToLeadMinutes">End of the range in minutes ahead, exclusive (inclusive for the last range).</param>
/// <param name="SampleSize">Pairs behind the figures. 0 means no data yet.</param>
/// <param name="MeanAbsoluteErrorGco2PerKwh">Average size of the error, in gCO2/kWh.</param>
/// <param name="MeanAbsolutePercentError">Average error as a percentage of the reference value.</param>
public sealed record AccuracyBucketDto(
    string Label,
    int FromLeadMinutes,
    int ToLeadMinutes,
    int SampleSize,
    double? MeanAbsoluteErrorGco2PerKwh,
    double? MeanAbsolutePercentError);

/// <summary>Forecast accuracy for Great Britain.</summary>
/// <param name="Days">Days looked back.</param>
/// <param name="From">Start of the window (UTC).</param>
/// <param name="To">End of the window (UTC), the start of the current half hour.</param>
/// <param name="PublishedForecast">The data provider's own forecast against actuals, one overall figure.</param>
/// <param name="ByLeadTime">Our stored forecasts against actuals, by how far ahead they were made.</param>
public sealed record NationalAccuracyResponse(
    int Days,
    DateTimeOffset From,
    DateTimeOffset To,
    AccuracySummaryDto PublishedForecast,
    IReadOnlyList<AccuracyBucketDto> ByLeadTime);

/// <summary>How much a region's forecasts moved as the period approached.</summary>
/// <param name="RegionId">Region id.</param>
/// <param name="Days">Days looked back.</param>
/// <param name="From">Start of the window (UTC).</param>
/// <param name="To">End of the window (UTC).</param>
/// <param name="ByLeadTime">Revision size by how far ahead the early forecast was made.</param>
public sealed record RevisionResponse(
    int RegionId,
    int Days,
    DateTimeOffset From,
    DateTimeOffset To,
    IReadOnlyList<AccuracyBucketDto> ByLeadTime);
