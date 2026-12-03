import { TestBed } from '@angular/core/testing';
import { ForecastChart } from './forecast-chart';

const points = Array.from({ length: 6 }, (_, i) => ({
  periodStart: new Date(Date.UTC(2026, 11, 3, 12, 30 * i)).toISOString(),
  gco2PerKwh: 100 + i * 20,
  index: i < 3 ? 'low' : 'high',
}));

describe('ForecastChart', () => {
  function create(highlight: { start: string; end: string } | null = null) {
    const fixture = TestBed.createComponent(ForecastChart);
    fixture.componentRef.setInput('points', points);
    fixture.componentRef.setInput('highlight', highlight);
    fixture.detectChanges();
    return fixture.nativeElement as HTMLElement;
  }

  it('draws one bar per forecast period', () => {
    expect(create().querySelectorAll('rect.bar').length).toBe(6);
  });

  it('colours bars by the intensity band the API reported', () => {
    const bars = create().querySelectorAll('rect.bar');

    expect(bars[0].classList).toContain('band-low');
    expect(bars[5].classList).toContain('band-high');
  });

  it('describes the chart in words for screen readers and offers a data table', () => {
    const el = create();

    expect(el.querySelector('svg')?.getAttribute('role')).toBe('img');
    expect(el.querySelector('svg')?.getAttribute('aria-label')).toContain('100');
    expect(el.querySelectorAll('details table tbody tr').length).toBe(6);
  });

  it('marks the bars inside the highlighted window', () => {
    // 13:00 up to 14:00 covers the periods starting 13:00 and 13:30
    const el = create({ start: '2026-12-03T13:00:00Z', end: '2026-12-03T14:00:00Z' });

    const marked = Array.from(el.querySelectorAll('rect.bar')).map((b) =>
      b.classList.contains('in-window'),
    );
    expect(marked).toEqual([false, false, true, true, false, false]);
  });
});
