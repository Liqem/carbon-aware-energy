import { expect, test } from '@playwright/test';

test.describe('navigation and hosting', () => {
  test('moves between the three pages without a full reload', async ({ page }) => {
    await page.goto('/');
    await page.evaluate(() => ((window as unknown as { marker: string }).marker = 'same-document'));

    await page.getByRole('link', { name: 'Planner' }).click();
    await expect(page).toHaveURL(/\/planner$/);
    await page.getByRole('link', { name: 'Accuracy' }).click();
    await expect(page).toHaveURL(/\/accuracy$/);
    await page.getByRole('link', { name: 'Dashboard' }).click();
    await expect(page).toHaveURL(/\/$/);

    expect(await page.evaluate(() => (window as unknown as { marker: string }).marker)).toBe('same-document');
  });

  test('refreshing on a deep link still shows the app', async ({ page }) => {
    await page.goto('/planner');
    await page.reload();

    await expect(page.getByRole('button', { name: 'Find the greenest time' })).toBeVisible();
  });

  test('marks the current page in the navigation', async ({ page }) => {
    await page.goto('/accuracy');

    await expect(page.getByRole('link', { name: 'Accuracy' })).toHaveClass(/active/);
    await expect(page.getByRole('link', { name: 'Dashboard' })).not.toHaveClass(/active/);
  });

  test('credits the data source', async ({ page }) => {
    await page.goto('/');

    await expect(page.getByRole('contentinfo')).toContainText('NESO Carbon Intensity API');
  });

  test('serves Swagger and the health check from the same server', async ({ request }) => {
    expect((await request.get('/health')).ok()).toBe(true);
    expect((await request.get('/swagger/v1/swagger.json')).ok()).toBe(true);
  });

  test('keeps the ingest endpoint closed to requests without the key', async ({ request }) => {
    const response = await request.post('/api/ingest');

    expect(response.status()).toBe(401);
  });
});
