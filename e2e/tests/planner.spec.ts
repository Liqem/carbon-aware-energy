import { expect, test } from '@playwright/test';
import { HALF_HOUR_MS, firstStoredPeriod, ukClock } from './support';

test.describe('planner', () => {
  test('recommends the greenest window and says how much carbon it saves', async ({ page, request }) => {
    const anchor = await firstStoredPeriod(request);
    await page.goto('/planner');

    await page.getByRole('button', { name: 'Find the greenest time' }).click();

    // Washing machine defaults: 2 hours at 0.5 kW. With the stub, the best two hours start at period 22.
    const result = page.locator('.result');
    await expect(result.getByRole('heading')).toContainText(
      `Start at`,
    );
    await expect(result.getByRole('heading')).toContainText(ukClock(new Date(anchor.getTime() + 22 * HALF_HOUR_MS)));
    await expect(result).toContainText(ukClock(new Date(anchor.getTime() + 26 * HALF_HOUR_MS)));
    // Average of the best window: (50 + 45 + 40 + 50 + 4 * 13) / 4 = 59.25. Starting now: 243.
    await expect(result).toContainText(/59\s+against\s+243/);
    await expect(result).toContainText('76%');
    await expect(result).toContainText(/Uses about 1\s*kWh/);
  });

  test('highlights the recommended window on the chart', async ({ page }) => {
    await page.goto('/planner');

    await page.getByRole('button', { name: 'Find the greenest time' }).click();

    await expect(page.locator('rect.bar.in-window')).toHaveCount(4);
  });

  test('picking an appliance fills in its typical duration and power', async ({ page }) => {
    await page.goto('/planner');

    await page.getByLabel('What do you want to run?').selectOption({ index: 1 });

    await expect(page.getByLabel('Duration (minutes)')).not.toHaveValue('');
    await expect(page.getByLabel('Power (kW)')).not.toHaveValue('');
  });

  test('a longer job is recommended its own window', async ({ page, request }) => {
    const anchor = await firstStoredPeriod(request);
    await page.goto('/planner');

    await page.getByLabel('Duration (minutes)').fill('240');
    await page.getByRole('button', { name: 'Find the greenest time' }).click();

    // Best four hours (8 periods) in the dip: the sum is lowest when centred on the minimum at period 24.
    await expect(page.locator('.result h2')).toContainText(
      ukClock(new Date(anchor.getTime() + 20 * HALF_HOUR_MS)),
    );
  });

  test('can be driven entirely from the keyboard', async ({ page }) => {
    await page.goto('/planner');

    await page.getByLabel('Duration (minutes)').focus();
    await page.keyboard.press('Tab'); // power
    await page.keyboard.press('Tab'); // deadline
    await page.keyboard.press('Tab'); // submit button
    await expect(page.getByRole('button', { name: 'Find the greenest time' })).toBeFocused();
    await page.keyboard.press('Enter');

    await expect(page.locator('.result')).toBeVisible();
  });
});
