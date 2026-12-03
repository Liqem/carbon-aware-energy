import { expect, test, type Page } from '@playwright/test';

/**
 * Measures Cumulative Layout Shift: how much visible content jumps around while the page loads.
 * Google rates a score under 0.1 as good. A slow API is simulated, because on a fast connection the
 * loading messages disappear before anything can visibly jump.
 */
async function layoutShiftWhileLoading(page: Page, path: string): Promise<number> {
  await page.route('**/api/**', async (route) => {
    await new Promise((resolve) => setTimeout(resolve, 400));
    await route.continue();
  });
  await page.addInitScript(() => {
    (window as unknown as { __cls: number }).__cls = 0;
    new PerformanceObserver((list) => {
      for (const entry of list.getEntries() as unknown as { value: number; hadRecentInput: boolean }[]) {
        if (!entry.hadRecentInput) (window as unknown as { __cls: number }).__cls += entry.value;
      }
    }).observe({ type: 'layout-shift', buffered: true });
  });

  await page.goto(path);
  await expect(page.locator('main')).not.toContainText(/Loading|Working it out/);
  await page.waitForTimeout(500); // let any late shift be recorded

  return page.evaluate(() => (window as unknown as { __cls: number }).__cls);
}

test.describe('layout stability while data loads', () => {
  // A phone-sized screen, like Lighthouse uses, because the footer is on screen there while content loads.
  test.use({ viewport: { width: 412, height: 823 } });

  for (const { name, path } of [
    { name: 'dashboard', path: '/' },
    { name: 'planner', path: '/planner' },
    { name: 'accuracy', path: '/accuracy' },
  ]) {
    test(`${name} does not jump around`, async ({ page }) => {
      const shift = await layoutShiftWhileLoading(page, path);

      expect(shift).toBeLessThan(0.1);
    });
  }
});
