// Turns the raw coverage reports into one honest number per side, plus badge files.
// Pure functions only: reading files and writing output happens in cli.mjs.

// Not counted:
//  - generated EF migrations, and any other generated code (build output and .g.cs files)
//  - the shared test helpers
//  - the Functions host entry point: five lines that start the Azure host and cannot run without it.
//    The code it wires up (Startup) is counted and tested.
// The same exclusions are described in docs/metrics.md.
const EXCLUDED = [
  /\/Migrations\//,
  /\/obj\//,
  /\.g\.cs$/,
  /CarbonAware\.Functions\/Program\.cs$/,
  /FakeNesoClient\.cs$/,
  /SqlServerFixture\.cs$/,
];

/** Percentage to one decimal place, or null when there is nothing to measure. */
export function percent(covered, total) {
  return total === 0 ? null : Math.round((covered / total) * 1000) / 10;
}

/**
 * Line coverage from one or more Cobertura reports (the .NET side). Each test project writes its own
 * report, so a line counts as covered if any report hit it.
 */
export function coberturaLines(reports) {
  const lines = new Map();
  for (const xml of reports) {
    // Each report gives file names relative to its own source root, and the root differs between test
    // projects. Join them so the same file always gets the same key.
    const root = /<source>([^<]*)<\/source>/.exec(xml)?.[1] ?? '';
    for (const cls of xml.matchAll(/<class\b[^>]*\bfilename="([^"]*)"[^>]*>([\s\S]*?)<\/class>/g)) {
      const [, relative, body] = cls;
      const file = (root + relative).replaceAll('\\', '/');
      if (EXCLUDED.some((pattern) => pattern.test(file))) continue;
      for (const line of body.matchAll(/<line\b[^>]*\bnumber="(\d+)"[^>]*\bhits="(\d+)"/g)) {
        const key = `${file}|${line[1]}`;
        lines.set(key, (lines.get(key) ?? false) || Number(line[2]) > 0);
      }
    }
  }
  const covered = [...lines.values()].filter(Boolean).length;
  return { covered, total: lines.size };
}
/** Line coverage from the Clover report that Vitest writes for the Angular app. */
export function cloverLines(xml) {
  let covered = 0;
  let total = 0;
  for (const line of xml.matchAll(/<line\b[^>]*\bcount="(\d+)"/g)) {
    total += 1;
    if (Number(line[1]) > 0) covered += 1;
  }
  return { covered, total };
}

/** A shields.io "endpoint" badge. An unknown value is shown as unknown, never as 0%. */
export function badge(label, value) {
  if (value === null) return { schemaVersion: 1, label, message: 'unknown', color: 'lightgrey' };
  const color = value >= 90 ? 'brightgreen' : value >= 80 ? 'yellowgreen' : value >= 60 ? 'orange' : 'red';
  return { schemaVersion: 1, label, message: `${value.toFixed(1)}%`, color };
}

/** Markdown for the GitHub job summary. Shows the counts so the percentage can be checked by hand. */
export function formatSummary({ backend, frontend }) {
  const row = (name, { covered, total }) => `| ${name} | ${percent(covered, total) ?? 'unknown'}% | ${covered} of ${total} lines |`;
  return ['## Line coverage', '', '| Part | Coverage | Lines |', '| --- | --- | --- |', row('Back end', backend), row('Front end', frontend), ''].join('\n');
}
