import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { bandClass } from '../shared/intensity';
import { ChartPoint, layoutBars } from './chart-geometry';

/** A time range to emphasise, for example the planner's recommended window. */
export interface HighlightWindow {
  start: string;
  end: string;
}

/**
 * Bar chart of half-hourly carbon intensity.
 *
 * Drawn as plain SVG instead of using a charting library: the chart is one bar per half hour, so a
 * library would add bundle size and a layer to learn for no benefit, and every line here can be explained.
 *
 * Accessibility: colour is never the only signal. The SVG has a text summary, each bar has a
 * tooltip, the legend names the bands, and a collapsible table holds the exact numbers.
 */
@Component({
  selector: 'app-forecast-chart',
  imports: [DatePipe],
  templateUrl: './forecast-chart.html',
  styleUrl: './forecast-chart.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ForecastChart {
  /** Forecast values in time order. */
  readonly points = input.required<ChartPoint[]>();
  /** Bars whose period starts inside this range are outlined. */
  readonly highlight = input<HighlightWindow | null>(null);

  protected readonly width = 720;
  protected readonly height = 260;
  protected readonly bands = ['very low', 'low', 'moderate', 'high', 'very high'];
  protected readonly bandClass = bandClass;

  protected readonly layout = computed(() =>
    layoutBars(this.points(), this.width, this.height, {
      top: 26,
      right: 12,
      bottom: 28,
      left: 44,
    }),
  );

  /** Every sixth hour gets a time label, which keeps the axis readable on a phone. */
  protected readonly labelled = computed(() => this.layout().bars.filter((_, i) => i % 12 === 0));

  protected readonly summary = computed(() => {
    const values = this.points().map((p) => p.gco2PerKwh);
    if (!values.length) {
      return 'No forecast data to show.';
    }
    return `Bar chart of forecast carbon intensity over ${values.length} half hours. Lowest ${Math.min(...values)}, highest ${Math.max(...values)} grams of CO2 per kWh.`;
  });

  /** Whether a period falls inside the highlighted window. Start is inclusive, end exclusive. */
  protected inWindow(periodStart: string): boolean {
    const window = this.highlight();
    if (!window) {
      return false;
    }
    const t = new Date(periodStart).getTime();
    return t >= new Date(window.start).getTime() && t < new Date(window.end).getTime();
  }
}
