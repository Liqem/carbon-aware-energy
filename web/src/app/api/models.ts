/** Shapes returned by the API. They mirror the C# records in `src/CarbonAware.Api/Contracts.cs`. */

/** A region the user can pick. */
export interface Region {
  id: number;
  name: string;
}

/** One half hour of forecast. */
export interface ForecastPoint {
  /** Start of the half hour, ISO 8601 in UTC. */
  periodStart: string;
  /** Forecast carbon intensity in grams of CO2 per kWh. */
  gco2PerKwh: number;
  /** Band label from the data provider, such as "low" or "very high". */
  index: string;
}

/** A region's forecast as of the latest fetch. */
export interface Forecast {
  regionId: number;
  /** When the forecast was fetched. Shown to the user so they can judge how fresh it is. */
  forecastIssuedAt: string;
  points: ForecastPoint[];
}

/** What the planner sends. Optional fields are omitted from the request when undefined. */
export interface RecommendationRequest {
  regionId: number;
  durationMinutes: number;
  /** ISO 8601 UTC. The task must finish by then. */
  deadlineUtc?: string;
  /** Power draw in kW. Without it the API cannot work out energy or CO2 saved. */
  powerKw?: number;
}

/** The best time to run a task. */
export interface Recommendation {
  regionId: number;
  forecastIssuedAt: string;
  start: string;
  end: string;
  averageGco2PerKwh: number;
  runNowAverageGco2PerKwh: number;
  savingPercent: number;
  energyKwh: number | null;
  gramsCo2Saved: number | null;
}
