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
