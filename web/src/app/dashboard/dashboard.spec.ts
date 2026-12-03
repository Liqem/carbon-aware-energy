import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { CarbonApiService } from '../api/carbon-api.service';
import { Forecast, Region } from '../api/models';
import { Dashboard } from './dashboard';

const regions: Region[] = [
  { id: 5, name: 'Yorkshire' },
  { id: 13, name: 'London' },
];

const forecast: Forecast = {
  regionId: 13,
  forecastIssuedAt: '2026-12-03T12:00:00Z',
  points: [
    { periodStart: '2026-12-03T12:00:00Z', gco2PerKwh: 245, index: 'very high' },
    { periodStart: '2026-12-03T12:30:00Z', gco2PerKwh: 230, index: 'high' },
  ],
};

describe('Dashboard', () => {
  let api: { getRegions: ReturnType<typeof vi.fn>; getForecast: ReturnType<typeof vi.fn> };

  beforeEach(() => {
    api = { getRegions: vi.fn(() => of(regions)), getForecast: vi.fn(() => of(forecast)) };
    TestBed.configureTestingModule({ providers: [{ provide: CarbonApiService, useValue: api }] });
  });

  async function render() {
    const fixture = TestBed.createComponent(Dashboard);
    await fixture.whenStable();
    fixture.detectChanges();
    return { fixture, el: fixture.nativeElement as HTMLElement };
  }

  it('defaults to London and asks for 48 hours of forecast', async () => {
    const { el } = await render();

    expect(api.getForecast).toHaveBeenCalledWith(13, 48);
    expect((el.querySelector('select') as HTMLSelectElement).value).toBe('13');
  });

  it('shows the current intensity and its band as text, not only colour', async () => {
    const { el } = await render();

    expect(el.querySelector('.current-value')?.textContent).toContain('245');
    expect(el.querySelector('.current-band')?.textContent).toContain('very high');
  });

  it('headlines the lowest-intensity period in the forecast', async () => {
    const { el } = await render();

    const headline = el.querySelector('.headline')?.textContent ?? '';
    expect(headline).toContain('Greenest in the next 48 hours');
    expect(headline).toContain('230'); // lower than the 245 happening now
  });

  it('shows the chart and says how fresh the forecast is', async () => {
    const { el } = await render();

    expect(el.querySelectorAll('rect.bar').length).toBe(2);
    expect(el.querySelector('.issued')?.textContent).toContain('Forecast fetched');
  });

  it('loads a new forecast when the region changes', async () => {
    const { fixture, el } = await render();
    const select = el.querySelector('select') as HTMLSelectElement;

    select.value = '5';
    select.dispatchEvent(new Event('change'));
    await fixture.whenStable();

    expect(api.getForecast).toHaveBeenLastCalledWith(5, 48);
  });

  it('shows the API message and lets the user retry when loading fails', async () => {
    api.getForecast.mockReturnValueOnce(
      throwError(
        () =>
          new HttpErrorResponse({
            status: 404,
            error: { detail: 'No forecast has been stored for this region yet.' },
          }),
      ),
    );
    const { fixture, el } = await render();

    expect(el.querySelector('[role=alert]')?.textContent).toContain('No forecast has been stored');

    (el.querySelector('button.retry') as HTMLButtonElement).click();
    await fixture.whenStable();
    fixture.detectChanges();

    expect(el.querySelector('[role=alert]')).toBeNull();
    expect(el.querySelector('.current-value')?.textContent).toContain('245');
  });
});
