import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { of, throwError } from 'rxjs';
import { CarbonApiService } from '../api/carbon-api.service';
import { Forecast, Recommendation, Region } from '../api/models';
import { Planner } from './planner';

const regions: Region[] = [{ id: 13, name: 'London' }];

const forecast: Forecast = {
  regionId: 13,
  forecastIssuedAt: '2026-12-03T12:00:00Z',
  points: [{ periodStart: '2026-12-03T12:00:00Z', gco2PerKwh: 300, index: 'high' }],
};

const recommendation: Recommendation = {
  regionId: 13,
  forecastIssuedAt: '2026-12-03T12:00:00Z',
  start: '2026-12-04T02:30:00Z',
  end: '2026-12-04T06:30:00Z',
  averageGco2PerKwh: 100,
  runNowAverageGco2PerKwh: 300,
  savingPercent: 66.7,
  energyKwh: 28,
  gramsCo2Saved: 400,
};

describe('Planner', () => {
  let api: {
    getRegions: ReturnType<typeof vi.fn>;
    getForecast: ReturnType<typeof vi.fn>;
    getRecommendation: ReturnType<typeof vi.fn>;
  };

  beforeEach(() => {
    api = {
      getRegions: vi.fn(() => of(regions)),
      getForecast: vi.fn(() => of(forecast)),
      getRecommendation: vi.fn(() => of(recommendation)),
    };
    TestBed.configureTestingModule({ providers: [{ provide: CarbonApiService, useValue: api }] });
  });

  async function render() {
    const fixture = TestBed.createComponent(Planner);
    await fixture.whenStable();
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    const input = (id: string) =>
      el.querySelector(`#${id}`) as HTMLInputElement | HTMLSelectElement;
    const change = async (id: string, value: string) => {
      const field = input(id);
      field.value = value;
      field.dispatchEvent(new Event(field.tagName === 'SELECT' ? 'change' : 'input'));
      await fixture.whenStable();
      fixture.detectChanges();
    };
    const submit = async () => {
      (el.querySelector('form') as HTMLFormElement).dispatchEvent(new Event('submit'));
      await fixture.whenStable();
      fixture.detectChanges();
    };
    return { el, change, submit };
  }

  it('fills in duration and power when an appliance preset is chosen', async () => {
    const { el, change } = await render();

    await change('appliance', 'ev');

    expect((el.querySelector('#duration') as HTMLInputElement).value).toBe('240');
    expect((el.querySelector('#power') as HTMLInputElement).value).toBe('7');
  });

  it('asks the API for a recommendation with the chosen inputs', async () => {
    const { change, submit } = await render();
    await change('appliance', 'ev');
    await change('deadline', '12');

    await submit();

    const request = api.getRecommendation.mock.calls[0][0];
    expect(request).toMatchObject({ regionId: 13, durationMinutes: 240, powerKw: 7 });
    const hoursAhead = (new Date(request.deadlineUtc).getTime() - Date.now()) / 3_600_000;
    expect(hoursAhead).toBeCloseTo(12, 1);
  });

  it('shows the recommended window, the saving and the CO2 avoided', async () => {
    const { el, submit } = await render();

    await submit();

    const result = el.querySelector('.result')?.textContent ?? '';
    expect(result).toContain('67%');
    expect(result).toContain('400 g');
    expect(el.querySelectorAll('rect.bar.in-window').length).toBe(0); // the one-point forecast lies outside the window
  });

  it('says so when starting now is already the greenest option', async () => {
    api.getRecommendation.mockReturnValue(
      of({ ...recommendation, savingPercent: 0, gramsCo2Saved: 0 }),
    );
    const { el, submit } = await render();

    await submit();

    expect(el.querySelector('.result')?.textContent).toContain('already the greenest');
  });

  it('does not call the API for an invalid duration', async () => {
    const { el, change, submit } = await render();
    await change('duration', '0');

    await submit();

    expect(api.getRecommendation).not.toHaveBeenCalled();
    expect(el.querySelector('[role=alert]')?.textContent).toContain('duration');
  });

  it('shows the API explanation when no window fits', async () => {
    api.getRecommendation.mockReturnValue(
      throwError(
        () =>
          new HttpErrorResponse({
            status: 404,
            error: { detail: 'No complete window of that length fits before the deadline.' },
          }),
      ),
    );
    const { el, submit } = await render();

    await submit();

    expect(el.querySelector('[role=alert]')?.textContent).toContain('No complete window');
  });
});
