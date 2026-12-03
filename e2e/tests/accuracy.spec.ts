import { expect, test } from '@playwright/test';

test.describe('accuracy', () => {
  test('headlines the provider forecast error with its sample size', async ({ page }) => {
    await page.goto('/accuracy');

    // Stub rule: every past half hour has forecast 210 and actual 200, so the error is exactly 10 g (5%).
    const published = page.locator('.published');
    await expect(published.locator('.big')).toHaveText('10.0');
    await expect(published).toContainText('5.0%');
    await expect(published).toContainText(/Measured over \d+ half hours/);
  });

  test('is honest about lead times that have no data yet', async ({ page }) => {
    await page.goto('/accuracy');

    // One ingestion run has stored one snapshot per period, so most lead-time rows are still empty.
    await expect(page.locator('table.national')).toContainText('No data yet');
  });

  test('explains that region revisions are not accuracy', async ({ page }) => {
    await page.goto('/accuracy');

    await expect(page.getByText('not a measure of accuracy')).toBeVisible();
  });

  test('changing the look-back window reloads the page data', async ({ page }) => {
    await page.goto('/accuracy');
    const reload = page.waitForRequest((r) => r.url().includes('/api/accuracy/national?days=3'));

    await page.getByLabel('Look back').selectOption('3');

    await reload;
  });
});
