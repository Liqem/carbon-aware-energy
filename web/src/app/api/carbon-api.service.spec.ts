import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { CarbonApiService } from './carbon-api.service';

describe('CarbonApiService', () => {
  let service: CarbonApiService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(CarbonApiService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('gets the regions', () => {
    let result: unknown;
    service.getRegions().subscribe((r) => (result = r));

    const req = http.expectOne('/api/regions');
    expect(req.request.method).toBe('GET');
    req.flush([{ id: 13, name: 'London' }]);

    expect(result).toEqual([{ id: 13, name: 'London' }]);
  });

  it('gets a forecast with the requested number of hours', () => {
    service.getForecast(13, 48).subscribe();

    const req = http.expectOne((r) => r.url === '/api/regions/13/forecast');
    expect(req.request.params.get('hours')).toBe('48');
    req.flush({ regionId: 13, forecastIssuedAt: '2026-12-03T12:00:00Z', points: [] });
  });

  it('asks for national accuracy over a number of days', () => {
    service.getNationalAccuracy(7).subscribe();

    const req = http.expectOne((r) => r.url === '/api/accuracy/national');
    expect(req.request.params.get('days')).toBe('7');
    req.flush({});
  });

  it('asks for a region revisions over a number of days', () => {
    service.getRevisions(13, 14).subscribe();

    const req = http.expectOne((r) => r.url === '/api/accuracy/revisions');
    expect(req.request.params.get('regionId')).toBe('13');
    expect(req.request.params.get('days')).toBe('14');
    req.flush({});
  });

  it('sends only the recommendation parameters that were supplied', () => {
    service.getRecommendation({ regionId: 13, durationMinutes: 120 }).subscribe();

    const req = http.expectOne((r) => r.url === '/api/recommendations');
    expect(req.request.params.get('regionId')).toBe('13');
    expect(req.request.params.get('durationMinutes')).toBe('120');
    expect(req.request.params.has('powerKw')).toBe(false);
    expect(req.request.params.has('deadlineUtc')).toBe(false);
    req.flush({});
  });

  it('includes power and deadline when supplied', () => {
    service
      .getRecommendation({
        regionId: 5,
        durationMinutes: 240,
        powerKw: 7,
        deadlineUtc: '2026-12-04T06:00:00.000Z',
      })
      .subscribe();

    const req = http.expectOne((r) => r.url === '/api/recommendations');
    expect(req.request.params.get('powerKw')).toBe('7');
    expect(req.request.params.get('deadlineUtc')).toBe('2026-12-04T06:00:00.000Z');
    req.flush({});
  });
});
