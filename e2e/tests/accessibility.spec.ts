import AxeBuilder from '@axe-core/playwright';
import { expect, test } from '@playwright/test';

const PAGES = [
  { name: 'dashboard', path: '/' },
  { name: 'planner', path: '/planner' },
  { name: 'accuracy', path: '/accuracy' },
];

test.describe('accessibility (axe-core, WCAG 2.1 A and AA rules)', () => {
  for (const { name, path } of PAGES) {
    test(`${name} has no detectable violations`, async ({ page }) => {
      await page.goto(path);
      // Wait for real content so the scan sees the loaded page, not the loading message.
      await expect(page.locator('main')).not.toContainText('Loading');

      const results = await new AxeBuilder({ page }).withTags(['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa']).analyze();

      expect(
        results.violations.map((v) => `${v.id}: ${v.nodes.map((n) => n.target.join(' ')).join(', ')}`),
      ).toEqual([]);
    });
  }

  test('the dashboard is still accessible with the dirtiest bands showing', async ({ page }) => {
    // Colour contrast depends on the band colour, so check a page that shows every band at once.
    await page.route('**/api/regions/*/forecast*', async (route) => {
      const response = await route.fetch();
      const body = await response.json();
      const bands = ['very low', 'low', 'moderate', 'high', 'very high'];
      body.points = body.points.map((p: { index: string }, i: number) => ({ ...p, index: bands[i % bands.length] }));
      await route.fulfill({ response, json: body });
    });
    await page.goto('/');
    await page.getByText('Show the numbers as a table').click();

    const results = await new AxeBuilder({ page }).withTags(['wcag2a', 'wcag2aa']).analyze();

    expect(results.violations.map((v) => v.id)).toEqual([]);
  });
});
