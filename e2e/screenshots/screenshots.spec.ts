import { test } from '@playwright/test';

// Not a test of behaviour: it saves pictures for the README. The numbers come from the NESO stub
// (stub/neso-stub.mjs), so they are fixed example data, not real grid figures.
const out = '../docs/images';

test('dashboard', async ({ page }) => {
  await page.goto('/');
  await page.getByRole('img').first().waitFor();
  await page.screenshot({ path: `${out}/dashboard.png`, fullPage: true });
});

test('planner', async ({ page }) => {
  await page.goto('/planner');
  await page.getByRole('button', { name: 'Find the greenest time' }).click();
  await page.locator('.result').waitFor();
  await page.screenshot({ path: `${out}/planner.png`, fullPage: true });
});

test('accuracy', async ({ page }) => {
  await page.goto('/accuracy');
  await page.locator('.published').waitFor();
  await page.screenshot({ path: `${out}/accuracy.png`, fullPage: true });
});
