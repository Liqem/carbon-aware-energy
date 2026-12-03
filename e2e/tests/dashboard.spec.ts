import { expect, test } from '@playwright/test';
import { HALF_HOUR_MS, firstStoredPeriod, ukClock } from './support';

test.describe('dashboard', () => {
  test('shows the current intensity and the greenest time for London by default', async ({ page, request }) => {
    const anchor = await firstStoredPeriod(request);

    await page.goto('/');

    await expect(page.getByRole('heading', { name: 'Carbon-Aware Energy' })).toBeVisible();
    await expect(page.locator('#region')).toHaveValue('13');
    // Stub rule: London is 230 + 13 for every period before the dip.
    await expect(page.locator('.current-value').first()).toHaveText('243');
    await expect(page.locator('.current-band')).toHaveText('high');
    // The lowest stored value is period 24: 40 + 13, twelve hours after the first period.
    const greenest = page.locator('.headline > div').nth(1);
    await expect(greenest.locator('.current-value')).toHaveText('53');
    await expect(greenest).toContainText(ukClock(new Date(anchor.getTime() + 24 * HALF_HOUR_MS)));
  });

  test('draws one bar per half hour of the next 48 hours and describes the chart in words', async ({ page }) => {
    await page.goto('/');

    await expect(page.locator('svg[role=img] rect.bar')).toHaveCount(96);
    await expect(page.locator('svg[role=img]')).toHaveAttribute('aria-label', /lowest|greenest|g CO2\/kWh/i);
  });

  test('offers the exact numbers as a table', async ({ page }) => {
    await page.goto('/');

    await page.getByText('Show the numbers as a table').click();

    await expect(page.locator('figure table tbody tr')).toHaveCount(96);
  });

  test('changing the region changes the numbers', async ({ page }) => {
    await page.goto('/');
    await expect(page.locator('.current-value').first()).toHaveText('243');

    await page.locator('#region').selectOption({ label: 'Yorkshire' });

    // Yorkshire is region 5: 230 + 5.
    await expect(page.locator('.current-value').first()).toHaveText('235');
  });

  test('shows the API message and recovers when the forecast fails to load', async ({ page }) => {
    let failures = 1;
    await page.route('**/api/regions/*/forecast*', async (route) => {
      if (failures-- > 0) {
        await route.fulfill({
          status: 503,
          contentType: 'application/problem+json',
          body: JSON.stringify({ title: 'Unavailable', status: 503, detail: 'The forecast service is starting up.' }),
        });
      } else {
        await route.continue();
      }
    });

    await page.goto('/');

    await expect(page.getByRole('alert')).toContainText('The forecast service is starting up.');
    await page.getByRole('button', { name: 'Try again' }).click();
    await expect(page.getByRole('alert')).toHaveCount(0);
    await expect(page.locator('.current-value').first()).toHaveText('243');
  });
});
