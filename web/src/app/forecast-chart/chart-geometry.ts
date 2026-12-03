/** A forecast value as the chart needs it. */
export interface ChartPoint {
  periodStart: string;
  gco2PerKwh: number;
  index: string;
}

/** Space reserved around the plot area for axis labels, in SVG units. */
export interface Margin {
  top: number;
  right: number;
  bottom: number;
  left: number;
}

/** A positioned bar. */
export interface Bar {
  x: number;
  y: number;
  width: number;
  height: number;
  point: ChartPoint;
}

/** Everything the template needs to draw the chart. */
export interface ChartLayout {
  /** The value at the top of the y axis. */
  max: number;
  bars: Bar[];
  yTicks: { value: number; y: number }[];
}

const AXIS_STEP = 50;
const BAR_FILL_RATIO = 0.8;

/**
 * Turns data into pixel positions. Kept apart from the component so the maths can be tested
 * without a DOM.
 *
 * The y axis always starts at zero. A truncated axis would make a small change look large, which
 * is misleading on a chart whose point is to compare cleaner and dirtier hours.
 */
export function layoutBars(
  points: ChartPoint[],
  width: number,
  height: number,
  margin: Margin,
): ChartLayout {
  const plotWidth = width - margin.left - margin.right;
  const plotHeight = height - margin.top - margin.bottom;
  const highest = points.reduce((m, p) => Math.max(m, p.gco2PerKwh), 0);
  // Round up to a multiple of 50 so the axis labels are tidy numbers, with a floor so an all-zero day still draws an axis.
  const max = Math.max(Math.ceil(highest / AXIS_STEP) * AXIS_STEP, AXIS_STEP);

  const slot = points.length ? plotWidth / points.length : 0;
  const barWidth = slot * BAR_FILL_RATIO;
  const baseline = margin.top + plotHeight;

  const bars = points.map((point, i) => {
    const barHeight = (point.gco2PerKwh / max) * plotHeight;
    return {
      x: margin.left + i * slot + (slot - barWidth) / 2,
      y: baseline - barHeight,
      width: barWidth,
      height: barHeight,
      point,
    };
  });

  const yTicks = [0, max / 2, max].map((value) => ({
    value,
    y: baseline - (value / max) * plotHeight,
  }));
  return { max, bars, yTicks };
}
