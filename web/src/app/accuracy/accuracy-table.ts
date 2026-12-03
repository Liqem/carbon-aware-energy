import { DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { AccuracyBucket } from '../api/models';

/** Below this many samples a bucket's figures are shown with a warning, because a handful of points can mislead. */
export const FEW_SAMPLES = 30;

/**
 * Table of error by how far ahead a forecast was made, with a bar for each row.
 *
 * Empty buckets say "No data yet" instead of 0. A zero would read as a perfect forecast, which is
 * the opposite of the truth when nothing has been measured.
 */
@Component({
  selector: 'app-accuracy-table',
  imports: [DecimalPipe],
  templateUrl: './accuracy-table.html',
  styleUrl: './accuracy-table.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AccuracyTable {
  /** One row per lead-time bucket, shortest lead first. */
  readonly buckets = input.required<AccuracyBucket[]>();
  /** Column heading for the error, for example "Mean error" or "Mean revision". */
  readonly errorLabel = input('Mean error');
  /** CSS hook for the table element. */
  readonly kind = input('');

  /** The largest error, which the longest bar is scaled to. */
  private readonly maxError = computed(() =>
    Math.max(0, ...this.buckets().map((b) => b.meanAbsoluteErrorGco2PerKwh ?? 0)),
  );

  protected isFew(bucket: AccuracyBucket): boolean {
    return bucket.sampleSize > 0 && bucket.sampleSize < FEW_SAMPLES;
  }

  /** Bar length as a percentage of the largest error. */
  protected barPercent(bucket: AccuracyBucket): number {
    const max = this.maxError();
    return max > 0 ? ((bucket.meanAbsoluteErrorGco2PerKwh ?? 0) / max) * 100 : 0;
  }
}
