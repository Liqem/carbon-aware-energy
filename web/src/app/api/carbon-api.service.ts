import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import {
  Forecast,
  NationalAccuracy,
  Recommendation,
  RecommendationRequest,
  Region,
  RevisionAccuracy,
} from './models';

/**
 * The only place that knows the API's URLs. Components depend on this class, so tests can replace
 * it and a change to the API touches one file.
 *
 * URLs are relative (`/api/...`). In development the Angular dev server proxies them to the .NET
 * API (see `proxy.conf.json`), and in production both are served from the same origin, so no
 * CORS configuration is needed in either case.
 */
@Injectable({ providedIn: 'root' })
export class CarbonApiService {
  private readonly http = inject(HttpClient);

  /** Lists the 18 regions the data provider covers. */
  getRegions(): Observable<Region[]> {
    return this.http.get<Region[]>('/api/regions');
  }

  /**
   * Gets the latest stored forecast for a region, starting from the current half hour.
   * @param regionId Region id from {@link getRegions}.
   * @param hours How many hours ahead, 1 to 48.
   */
  getForecast(regionId: number, hours: number): Observable<Forecast> {
    const params = new HttpParams().set('hours', hours);
    return this.http.get<Forecast>(`/api/regions/${regionId}/forecast`, { params });
  }

  /**
   * Asks for the lowest-carbon window for a task.
   * Errors carry a ProblemDetails body; pass them to `problemMessage` to display them.
   */
  getRecommendation(request: RecommendationRequest): Observable<Recommendation> {
    let params = new HttpParams()
      .set('regionId', request.regionId)
      .set('durationMinutes', request.durationMinutes);
    // Optional values are left out entirely: an empty `powerKw=` would fail validation on the server.
    if (request.powerKw !== undefined) {
      params = params.set('powerKw', request.powerKw);
    }
    if (request.deadlineUtc !== undefined) {
      params = params.set('deadlineUtc', request.deadlineUtc);
    }
    return this.http.get<Recommendation>('/api/recommendations', { params });
  }

  /**
   * Forecast error for Great Britain over the last `days` days (1 to 14).
   * Sample sizes of 0 mean no data yet, not perfect accuracy.
   */
  getNationalAccuracy(days: number): Observable<NationalAccuracy> {
    const params = new HttpParams().set('days', days);
    return this.http.get<NationalAccuracy>('/api/accuracy/national', { params });
  }

  /** How much a region's forecasts changed as the period approached, over the last `days` days. */
  getRevisions(regionId: number, days: number): Observable<RevisionAccuracy> {
    const params = new HttpParams().set('regionId', regionId).set('days', days);
    return this.http.get<RevisionAccuracy>('/api/accuracy/revisions', { params });
  }
}
