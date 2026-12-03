import { DatePipe, DecimalPipe } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  computed,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { forkJoin } from 'rxjs';
import { CarbonApiService } from '../api/carbon-api.service';
import { Forecast, Recommendation, Region } from '../api/models';
import { problemMessage } from '../api/problem';
import { ForecastChart } from '../forecast-chart/forecast-chart';
import { deadlineFromNow, formatGrams } from '../shared/intensity';

/** Typical figures, shown to the user as editable defaults. They are approximations, not measurements. */
const APPLIANCES = [
  { id: 'washing', label: 'Washing machine', durationMinutes: 120, powerKw: 0.5 },
  { id: 'dishwasher', label: 'Dishwasher', durationMinutes: 120, powerKw: 1 },
  { id: 'dryer', label: 'Tumble dryer', durationMinutes: 120, powerKw: 2.5 },
  { id: 'ev', label: 'Electric car charge', durationMinutes: 240, powerKw: 7 },
  { id: 'custom', label: 'Something else', durationMinutes: 60, powerKw: 1 },
] as const;

const DEADLINE_CHOICES = [6, 12, 24, 48];
const DEFAULT_REGION_ID = 13;
const MAX_DURATION_MINUTES = 1440;

type Status = 'idle' | 'loading' | 'ready' | 'error';

/** Recommends the greenest time to run an appliance or charge an electric car. */
@Component({
  selector: 'app-planner',
  imports: [ForecastChart, DatePipe, DecimalPipe],
  templateUrl: './planner.html',
  styleUrl: './planner.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Planner {
  private readonly api = inject(CarbonApiService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly appliances = APPLIANCES;
  protected readonly deadlineChoices = DEADLINE_CHOICES;
  protected readonly formatGrams = formatGrams;

  protected readonly regions = signal<Region[]>([]);
  protected readonly regionId = signal(DEFAULT_REGION_ID);
  protected readonly appliance = signal<string>(APPLIANCES[0].id);
  protected readonly durationMinutes = signal<number>(APPLIANCES[0].durationMinutes);
  protected readonly powerKw = signal<number>(APPLIANCES[0].powerKw);
  protected readonly deadlineHours = signal(24);

  protected readonly status = signal<Status>('idle');
  protected readonly error = signal('');
  protected readonly recommendation = signal<Recommendation | null>(null);
  protected readonly forecast = signal<Forecast | null>(null);

  /** Passed to the chart so the recommended window is outlined. */
  protected readonly window = computed(() => {
    const r = this.recommendation();
    return r ? { start: r.start, end: r.end } : null;
  });

  /** Saving rounds to 0%, so there is nothing to wait for. */
  protected readonly alreadyBest = computed(
    () => Math.round(this.recommendation()?.savingPercent ?? 0) === 0,
  );

  constructor() {
    this.api
      .getRegions()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (regions) => this.regions.set(regions),
        error: (err) => this.fail(err),
      });
  }

  protected chooseRegion(event: Event): void {
    this.regionId.set(Number((event.target as HTMLSelectElement).value));
  }

  /** Picking an appliance fills in typical values, which the user can still change. */
  protected chooseAppliance(event: Event): void {
    const id = (event.target as HTMLSelectElement).value;
    const preset = APPLIANCES.find((a) => a.id === id);
    this.appliance.set(id);
    if (preset) {
      this.durationMinutes.set(preset.durationMinutes);
      this.powerKw.set(preset.powerKw);
    }
  }

  protected setDuration(event: Event): void {
    this.durationMinutes.set(Number((event.target as HTMLInputElement).value));
  }

  protected setPower(event: Event): void {
    this.powerKw.set(Number((event.target as HTMLInputElement).value));
  }

  protected setDeadline(event: Event): void {
    this.deadlineHours.set(Number((event.target as HTMLSelectElement).value));
  }

  /** Validates, then fetches the recommendation and the forecast it should be drawn on. */
  protected submit(event: Event): void {
    event.preventDefault();

    const duration = this.durationMinutes();
    if (!Number.isFinite(duration) || duration < 1 || duration > MAX_DURATION_MINUTES) {
      this.failWith('Enter a duration between 1 minute and 24 hours (1440 minutes).');
      return;
    }
    const power = this.powerKw();
    if (!Number.isFinite(power) || power <= 0 || power > 100) {
      this.failWith('Enter a power rating above 0 and up to 100 kW.');
      return;
    }

    this.status.set('loading');
    forkJoin({
      recommendation: this.api.getRecommendation({
        regionId: this.regionId(),
        durationMinutes: duration,
        powerKw: power,
        deadlineUtc: deadlineFromNow(this.deadlineHours()),
      }),
      forecast: this.api.getForecast(this.regionId(), 48),
    })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: ({ recommendation, forecast }) => {
          this.recommendation.set(recommendation);
          this.forecast.set(forecast);
          this.status.set('ready');
        },
        error: (err) => this.fail(err),
      });
  }

  private fail(err: unknown): void {
    this.failWith(problemMessage(err));
  }

  private failWith(message: string): void {
    this.recommendation.set(null);
    this.forecast.set(null);
    this.error.set(message);
    this.status.set('error');
  }
}
