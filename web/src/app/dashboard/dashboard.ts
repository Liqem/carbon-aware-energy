import { DatePipe } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  computed,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CarbonApiService } from '../api/carbon-api.service';
import { Forecast, Region } from '../api/models';
import { problemMessage } from '../api/problem';
import { ForecastChart } from '../forecast-chart/forecast-chart';
import { bandClass } from '../shared/intensity';

type Status = 'loading' | 'ready' | 'error';

const DEFAULT_REGION_ID = 13; // London: the largest population, so a sensible first view
const FORECAST_HOURS = 48; // the most the data provider forecasts for a region

/** Shows the next 48 hours of carbon intensity for the chosen region. */
@Component({
  selector: 'app-dashboard',
  imports: [ForecastChart, DatePipe],
  templateUrl: './dashboard.html',
  styleUrl: './dashboard.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Dashboard {
  private readonly api = inject(CarbonApiService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly regions = signal<Region[]>([]);
  protected readonly regionId = signal(DEFAULT_REGION_ID);
  protected readonly forecast = signal<Forecast | null>(null);
  protected readonly status = signal<Status>('loading');
  protected readonly error = signal('');
  protected readonly bandClass = bandClass;

  /** The period happening now. The API always starts the forecast from the current half hour. */
  protected readonly current = computed(() => this.forecast()?.points[0] ?? null);

  /** The cleanest upcoming half hour, which is the headline for "when should I use power?". */
  protected readonly greenest = computed(() => {
    const points = this.forecast()?.points ?? [];
    return points.length
      ? points.reduce((best, p) => (p.gco2PerKwh < best.gco2PerKwh ? p : best))
      : null;
  });

  constructor() {
    this.api
      .getRegions()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (regions) => {
          this.regions.set(regions);
          if (regions.length && !regions.some((r) => r.id === this.regionId())) {
            this.regionId.set(regions[0].id);
          }
          this.load();
        },
        error: (err) => this.fail(err),
      });
  }

  /** Called by the region dropdown. */
  protected selectRegion(event: Event): void {
    this.regionId.set(Number((event.target as HTMLSelectElement).value));
    this.load();
  }

  /** Fetches the forecast for the selected region. Also used by the retry button. */
  protected load(): void {
    this.status.set('loading');
    this.api
      .getForecast(this.regionId(), FORECAST_HOURS)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (forecast) => {
          this.forecast.set(forecast);
          this.status.set('ready');
        },
        error: (err) => this.fail(err),
      });
  }

  private fail(err: unknown): void {
    this.forecast.set(null);
    this.error.set(problemMessage(err));
    this.status.set('error');
  }
}
