import { layoutBars } from './chart-geometry';

const margin = { top: 10, right: 10, bottom: 20, left: 40 };
const point = (hour: number, gco2PerKwh: number) => ({
  periodStart: `2026-12-03T${String(hour).padStart(2, '0')}:00:00Z`,
  gco2PerKwh,
  index: 'moderate',
});

describe('layoutBars', () => {
  it('scales bar heights against a rounded-up maximum, with a zero baseline', () => {
    const layout = layoutBars([point(0, 100), point(1, 200)], 300, 120, margin);

    // plot height is 120 - 10 - 20 = 90, and the axis maximum is 200
    expect(layout.max).toBe(200);
    expect(layout.bars[1].height).toBeCloseTo(90);
    expect(layout.bars[0].height).toBeCloseTo(45);
    expect(layout.bars[0].y + layout.bars[0].height).toBeCloseTo(100); // all bars end on the same baseline
  });

  it('rounds the axis maximum up to the next 50', () => {
    expect(layoutBars([point(0, 201)], 300, 120, margin).max).toBe(250);
  });

  it('places bars left to right inside the plot area without overlap', () => {
    const { bars } = layoutBars([point(0, 10), point(1, 10), point(2, 10)], 340, 120, margin);

    expect(bars[0].x).toBeGreaterThanOrEqual(margin.left);
    expect(bars[1].x).toBeGreaterThan(bars[0].x + bars[0].width - 0.0001);
    expect(bars[2].x + bars[2].width).toBeLessThanOrEqual(340 - margin.right);
  });

  it('returns ticks from zero to the maximum', () => {
    const { yTicks } = layoutBars([point(0, 200)], 300, 120, margin);

    expect(yTicks.map((t) => t.value)).toEqual([0, 100, 200]);
  });

  it('copes with no data and with all-zero data', () => {
    expect(layoutBars([], 300, 120, margin).bars).toEqual([]);
    const zero = layoutBars([point(0, 0)], 300, 120, margin);
    expect(zero.max).toBe(50);
    expect(zero.bars[0].height).toBe(0);
  });
});
