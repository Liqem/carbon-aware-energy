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
import { CarbonApiService } from '../api/carbon-api.service';
import { NationalAccuracy, Region, RevisionAccuracy } from '../api/models';
import { problemMessage } from '../api/problem';
import { AccuracyTable } from './accuracy-table';

type Status = 'loading' | 'ready' | 'error';

const DAY_CHOICES = [1, 3, 7, 14]; // the API allows 1 to 14
const DEFAULT_DAYS = 7;
const DEFAULT_REGION_ID = 13;

/**
 * How good the forecasts have been. This page is deliberately blunt about what has and has not been
 * measured: a number is shown with the count behind it, and missing data is shown as missing.
 */
@Component({
  selector: 'app-accuracy',
  imports: [AccuracyTable, DatePipe, DecimalPipe],
  templateUrl: './accuracy.html',
  styleUrl: './accuracy.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Accuracy {
  private readonly api = inject(CarbonApiService);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly dayChoices = DAY_CHOICES;
  protected readonly regions = signal<Region[]>([]);
  protected readonly days = signal(DEFAULT_DAYS);
  protected readonly regionId = signal(DEFAULT_REGION_ID);

  protected readonly national = signal<NationalAccuracy | null>(null);
  protected readonly nationalStatus = signal<Status>('loading');
  protected readonly nationalError = signal('');

  protected readonly revisions = signal<RevisionAccuracy | null>(null);
  protected readonly revisionStatus = signal<Status>('loading');
  protected readonly revisionError = signal('');

  /** What each section shows. While refreshing, the figures already on screen stay until the new ones arrive. */
  protected readonly nationalView = computed(() =>
    this.nationalStatus() === 'loading' && this.national() !== null
      ? 'ready'
      : this.nationalStatus(),
  );
  protected readonly revisionView = computed(() =>
    this.revisionStatus() === 'loading' && this.revisions() !== null
      ? 'ready'
      : this.revisionStatus(),
  );
  /**
   * True until each view has loaded once. The sections are held back until then, so they appear
   * together instead of pushing each other down the page as each request finishes. After the first
   * load, changing the period updates in place and keeps the old figures on screen.
   */
  protected readonly firstLoad = computed(
    () =>
      (this.national() === null && this.nationalStatus() === 'loading') ||
      (this.revisions() === null && this.revisionStatus() === 'loading'),
  );

  constructor() {
    this.api
      .getRegions()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({ next: (regions) => this.regions.set(regions) });
    this.loadNational();
    this.loadRevisions();
  }

  protected chooseDays(event: Event): void {
    this.days.set(Number((event.target as HTMLSelectElement).value));
    this.loadNational();
    this.loadRevisions();
  }

  protected chooseRegion(event: Event): void {
    this.regionId.set(Number((event.target as HTMLSelectElement).value));
    this.loadRevisions();
  }

  /** Also used by the retry button. */
  protected loadNational(): void {
    this.nationalStatus.set('loading');
    this.api
      .getNationalAccuracy(this.days())
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (data) => {
          this.national.set(data);
          this.nationalStatus.set('ready');
        },
        error: (err) => {
          this.nationalError.set(problemMessage(err));
          this.nationalStatus.set('error');
        },
      });
  }

  /** Also used by the retry button. */
  protected loadRevisions(): void {
    this.revisionStatus.set('loading');
    this.api
      .getRevisions(this.regionId(), this.days())
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (data) => {
          this.revisions.set(data);
          this.revisionStatus.set('ready');
        },
        error: (err) => {
          this.revisionError.set(problemMessage(err));
          this.revisionStatus.set('error');
        },
      });
  }
}
