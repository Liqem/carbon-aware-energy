import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { Subject, of, throwError } from 'rxjs';
import { CarbonApiService } from '../api/carbon-api.service';
import { AccuracyBucket, NationalAccuracy, RevisionAccuracy, Region } from '../api/models';
import { Accuracy } from './accuracy';

const bucket = (
  label: string,
  n: number,
  mae: number | null,
  mape: number | null,
): AccuracyBucket => ({
  label,
  fromLeadMinutes: 0,
  toLeadMinutes: 60,
  sampleSize: n,
  meanAbsoluteErrorGco2PerKwh: mae,
  meanAbsolutePercentError: mape,
});

const national: NationalAccuracy = {
  days: 7,
  from: '2026-11-26T19:30:00Z',
  to: '2026-12-03T19:30:00Z',
  publishedForecast: {
    sampleSize: 335,
    meanAbsoluteErrorGco2PerKwh: 10.5,
    meanAbsolutePercentError: 7.5,
  },
  byLeadTime: [
    bucket('0-1 h', 3, 10, 4),
    bucket('1-3 h', 0, null, null),
    bucket('3-6 h', 120, 20, 9),
    bucket('6-12 h', 120, 40, 18),
  ],
};

const revisions: RevisionAccuracy = {
  regionId: 13,
  days: 7,
  from: national.from,
  to: national.to,
  byLeadTime: [bucket('0-1 h', 50, 5, 2), bucket('1-3 h', 0, null, null)],
};

const regions: Region[] = [
  { id: 5, name: 'Yorkshire' },
  { id: 13, name: 'London' },
];

describe('Accuracy', () => {
  let api: {
    getRegions: ReturnType<typeof vi.fn>;
    getNationalAccuracy: ReturnType<typeof vi.fn>;
    getRevisions: ReturnType<typeof vi.fn>;
  };

  beforeEach(() => {
    api = {
      getRegions: vi.fn(() => of(regions)),
      getNationalAccuracy: vi.fn(() => of(national)),
      getRevisions: vi.fn(() => of(revisions)),
    };
    TestBed.configureTestingModule({ providers: [{ provide: CarbonApiService, useValue: api }] });
  });

  async function render() {
    const fixture = TestBed.createComponent(Accuracy);
    await fixture.whenStable();
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    const choose = async (id: string, value: string) => {
      const select = el.querySelector(`#${id}`) as HTMLSelectElement;
      select.value = value;
      select.dispatchEvent(new Event('change'));
      await fixture.whenStable();
      fixture.detectChanges();
    };
    return { fixture, el, choose };
  }

  it('shows one loading message until both requests are back, then every section at once', async () => {
    // Sections that appear one by one push each other down the page, which Lighthouse scored as a layout shift.
    const nationalReply = new Subject<NationalAccuracy>();
    const revisionReply = new Subject<RevisionAccuracy>();
    api.getNationalAccuracy.mockReturnValue(nationalReply);
    api.getRevisions.mockReturnValue(revisionReply);
    const { fixture, el } = await render();

    expect(el.querySelector('[role=status]')?.textContent).toContain('Loading');
    expect(el.querySelector('.published')).toBeNull();

    nationalReply.next(national);
    fixture.detectChanges();
    expect(el.querySelector('.published')).toBeNull();
    expect(el.querySelector('table.national')).toBeNull();

    revisionReply.next(revisions);
    fixture.detectChanges();
    expect(el.querySelector('[role=status]')).toBeNull();
    expect(el.querySelector('.published')).not.toBeNull();
    expect(el.querySelector('table.national')).not.toBeNull();
    expect(el.querySelector('table.revisions')).not.toBeNull();
  });

  it('keeps the current figures on screen while a new look-back period loads', async () => {
    const { fixture, el, choose } = await render();
    api.getNationalAccuracy.mockReturnValue(new Subject<NationalAccuracy>());

    await choose('days', '14');
    fixture.detectChanges();

    expect(el.querySelector('.published')?.textContent).toContain('335');
  });

  it('loads a week of national accuracy and London revisions by default', async () => {
    await render();

    expect(api.getNationalAccuracy).toHaveBeenCalledWith(7);
    expect(api.getRevisions).toHaveBeenCalledWith(13, 7);
  });

  it('headlines the provider forecast error with the number of half hours behind it', async () => {
    const { el } = await render();

    const published = el.querySelector('.published')?.textContent ?? '';
    expect(published).toContain('10.5');
    expect(published).toContain('7.5%');
    expect(published).toContain('335');
  });

  it('shows every lead time bucket in a table, and says so plainly when one has no data', async () => {
    const { el } = await render();

    const rows = el.querySelectorAll('table.national tbody tr');
    expect(rows.length).toBe(4);
    expect(rows[1].textContent).toContain('No data yet');
    expect(rows[1].textContent).not.toContain('0.0');
  });

  it('warns when a bucket rests on very few samples', async () => {
    const { el } = await render();

    const rows = el.querySelectorAll('table.national tbody tr');
    expect(rows[0].classList).toContain('few');
    expect(rows[0].textContent).toContain('only 3');
    expect(rows[2].classList).not.toContain('few');
    // An empty bucket is "no data", which is different from "few samples" and must not be flagged as one.
    expect(rows[1].classList).not.toContain('few');
  });

  it('draws bars scaled to the largest error so buckets can be compared at a glance', async () => {
    const { el } = await render();

    const bars = Array.from(el.querySelectorAll('table.national .bar')).map(
      (b) => (b as HTMLElement).style.width,
    );
    expect(bars).toContain('100%'); // the 40 g bucket is the largest
    expect(bars).toContain('50%'); // the 20 g bucket is half of it
  });

  it('reloads both views when the number of days changes', async () => {
    const { choose } = await render();

    await choose('days', '14');

    expect(api.getNationalAccuracy).toHaveBeenLastCalledWith(14);
    expect(api.getRevisions).toHaveBeenLastCalledWith(13, 14);
  });

  it('reloads only the revisions when the region changes', async () => {
    const { choose } = await render();

    await choose('region', '5');

    expect(api.getRevisions).toHaveBeenLastCalledWith(5, 7);
    expect(api.getNationalAccuracy).toHaveBeenCalledTimes(1);
  });

  it('explains what the revision table does and does not measure', async () => {
    const { el } = await render();

    expect(el.textContent).toContain('not a measure of accuracy');
  });

  it('shows the API message and lets the user retry when loading fails', async () => {
    api.getNationalAccuracy.mockReturnValueOnce(
      throwError(
        () =>
          new HttpErrorResponse({ status: 503, error: { detail: 'The service is starting up.' } }),
      ),
    );
    const { fixture, el } = await render();

    expect(el.querySelector('[role=alert]')?.textContent).toContain('The service is starting up.');

    (el.querySelector('button.retry') as HTMLButtonElement).click();
    await fixture.whenStable();
    fixture.detectChanges();

    expect(el.querySelector('[role=alert]')).toBeNull();
    expect(el.querySelector('.published')?.textContent).toContain('335');
  });
});
