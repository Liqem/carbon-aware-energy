import { chromium, expect, test } from '@playwright/test';
import lighthouse from 'lighthouse';
import { mkdirSync, writeFileSync } from 'node:fs';
import { median } from './stats';

const PAGES = [
  { name: 'Dashboard', path: '/' },
  { name: 'Planner', path: '/planner' },
  { name: 'Accuracy', path: '/accuracy' },
];
const RUNS_PER_PAGE = 3;

interface Run {
  performance: number;
  accessibility: number;
  bestPractices: number;
  fcpMs: number;
  lcpMs: number;
  tbtMs: number;
  cls: number;
  speedIndexMs: number;
  transferKb: number;
}

const DEBUG_PORT = 9333;

async function measureOnce(url: string): Promise<Run> {
  // Playwright starts its own Chromium with a debugging port, and Lighthouse attaches to it. The same
  // browser is used locally and in CI, and no extra launcher package is needed.
  const browser = await chromium.launch({ args: [`--remote-debugging-port=${DEBUG_PORT}`] });
  try {
    // Lighthouse's default settings: a simulated mid-range phone on a slow 4G connection. Deliberately harsh.
    const result = await lighthouse(url, {
      port: DEBUG_PORT,
      output: 'json',
      logLevel: 'error',
      onlyCategories: ['performance', 'accessibility', 'best-practices'],
    });
    const lhr = result!.lhr;
    const audit = (id: string) => lhr.audits[id].numericValue ?? Number.NaN;
    return {
      performance: lhr.categories.performance.score ?? Number.NaN,
      accessibility: lhr.categories.accessibility.score ?? Number.NaN,
      bestPractices: lhr.categories['best-practices'].score ?? Number.NaN,
      fcpMs: audit('first-contentful-paint'),
      lcpMs: audit('largest-contentful-paint'),
      tbtMs: audit('total-blocking-time'),
      cls: audit('cumulative-layout-shift'),
      speedIndexMs: audit('speed-index'),
      transferKb: audit('total-byte-weight') / 1024,
    };
  } finally {
    await browser.close();
  }
}

test('measures page load with Lighthouse and records the real numbers', async ({ baseURL }) => {
  const rows: Record<string, Run> = {};

  for (const page of PAGES) {
    const runs: Run[] = [];
    for (let i = 0; i < RUNS_PER_PAGE; i++) {
      runs.push(await measureOnce(`${baseURL}${page.path}`));
    }
    // The median of several runs is steadier than any single run.
    const pick = (f: (r: Run) => number) => median(runs.map(f));
    rows[page.name] = {
      performance: pick((r) => r.performance),
      accessibility: pick((r) => r.accessibility),
      bestPractices: pick((r) => r.bestPractices),
      fcpMs: pick((r) => r.fcpMs),
      lcpMs: pick((r) => r.lcpMs),
      tbtMs: pick((r) => r.tbtMs),
      cls: pick((r) => r.cls),
      speedIndexMs: pick((r) => r.speedIndexMs),
      transferKb: pick((r) => r.transferKb),
    };
  }

  mkdirSync('perf-results', { recursive: true });
  writeFileSync('perf-results/lighthouse.json', JSON.stringify({ runsPerPage: RUNS_PER_PAGE, pages: rows }, null, 2));
  writeFileSync('perf-results/lighthouse.md', toMarkdown(rows));
  console.log(toMarkdown(rows));

  for (const [name, row] of Object.entries(rows)) {
    for (const [metric, value] of Object.entries(row)) {
      expect(Number.isFinite(value), `${name} ${metric} should be a real number`).toBe(true);
    }
  }
});

function toMarkdown(rows: Record<string, Run>): string {
  const head = '| Page | Performance | Accessibility | Best practices | FCP | LCP | TBT | CLS | Speed Index | Transfer |\n| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |';
  const body = Object.entries(rows).map(
    ([name, r]) =>
      `| ${name} | ${Math.round(r.performance * 100)} | ${Math.round(r.accessibility * 100)} | ${Math.round(r.bestPractices * 100)} | ${Math.round(r.fcpMs)} ms | ${Math.round(r.lcpMs)} ms | ${Math.round(r.tbtMs)} ms | ${r.cls.toFixed(3)} | ${Math.round(r.speedIndexMs)} ms | ${Math.round(r.transferKb)} kB |`,
  );
  return `## Lighthouse (median of ${RUNS_PER_PAGE} runs, simulated mobile on slow 4G)\n\n${[head, ...body].join('\n')}\n`;
}
