import { APIRequestContext, expect } from '@playwright/test';

/** One half hour is 30 minutes. */
export const HALF_HOUR_MS = 30 * 60 * 1000;

/**
 * The start of the first stored period for a region. The NESO stub's numbers are defined relative to
 * this moment (see stub/neso-stub.mjs), so tests work out "12 hours ahead" from it instead of from the
 * clock. That keeps them correct even if a run crosses a half-hour boundary.
 */
export async function firstStoredPeriod(request: APIRequestContext, regionId = 13): Promise<Date> {
  const response = await request.get(`/api/regions/${regionId}/forecast?hours=1`);
  expect(response.ok()).toBe(true);
  const body = (await response.json()) as { points: { periodStart: string }[] };
  return new Date(body.points[0].periodStart);
}

/** "HH:mm" in UK time, which is how the app shows times (the Playwright config pins the zone). */
export function ukClock(date: Date): string {
  return new Intl.DateTimeFormat('en-GB', {
    timeZone: 'Europe/London',
    hour: '2-digit',
    minute: '2-digit',
    hour12: false,
  }).format(date);
}
