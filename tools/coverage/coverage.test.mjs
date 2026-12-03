import assert from 'node:assert/strict';
import { test } from 'node:test';
import { badge, cloverLines, coberturaLines, formatSummary, percent } from './coverage.mjs';

const cobertura = (classes) =>
  `<coverage><packages><package><classes>${classes
    .map(
      ([file, lines]) =>
        `<class filename="${file}"><lines>${lines.map(([n, h]) => `<line number="${n}" hits="${h}" />`).join('')}</lines></class>`,
    )
    .join('')}</classes></package></packages></coverage>`;

test('percent is rounded to one decimal place', () => {
  assert.equal(percent(583, 615), 94.8);
  assert.equal(percent(1, 3), 33.3);
});

test('percent of nothing is null, not 0 or 100', () => {
  assert.equal(percent(0, 0), null);
});

test('a line counts as covered when any report hit it', () => {
  const a = cobertura([['A.cs', [[1, 1], [2, 0]]]]);
  const b = cobertura([['A.cs', [[1, 0], [2, 3]]]]);
  assert.deepEqual(coberturaLines([a, b]), { covered: 2, total: 2 });
});

test('the same line in different files is counted separately', () => {
  const a = cobertura([['A.cs', [[1, 1]]], ['B.cs', [[1, 0]]]]);
  assert.deepEqual(coberturaLines([a]), { covered: 1, total: 2 });
});

test('migrations and test helpers are left out, as in docs/metrics.md', () => {
  const xml = cobertura([
    ['src/App/Real.cs', [[1, 1]]],
    ['src/Infrastructure/Migrations/2026_Init.cs', [[1, 0], [2, 0]]],
    ['tests/TestSupport/FakeNesoClient.cs', [[1, 0]]],
    ['tests/TestSupport/SqlServerFixture.cs', [[1, 0]]],
  ]);
  assert.deepEqual(coberturaLines([xml]), { covered: 1, total: 1 });
});

test('paths with backslashes are handled too', () => {
  const xml = cobertura([['src\\Infrastructure\\Migrations\\Init.cs', [[1, 0]]]]);
  assert.deepEqual(coberturaLines([xml]), { covered: 0, total: 0 });
});

test('clover lines are read per file and counted by whether they ran', () => {
  const xml = `<coverage><project><file path="a.ts"><line num="1" count="2" type="stmt"/><line num="2" count="0" type="stmt"/></file>
    <file path="b.ts"><line num="1" count="1" type="stmt"/></file></project></coverage>`;
  assert.deepEqual(cloverLines(xml), { covered: 2, total: 3 });
});

test('badge colour reflects the percentage and an unknown value is grey', () => {
  assert.deepEqual(badge('coverage', 94.8), { schemaVersion: 1, label: 'coverage', message: '94.8%', color: 'brightgreen' });
  assert.equal(badge('coverage', 82).color, 'yellowgreen');
  assert.equal(badge('coverage', 65).color, 'orange');
  assert.equal(badge('coverage', 40).color, 'red');
  assert.deepEqual(badge('coverage', null), { schemaVersion: 1, label: 'coverage', message: 'unknown', color: 'lightgrey' });
});

test('summary shows covered and total lines so the percentage can be checked', () => {
  const text = formatSummary({ backend: { covered: 583, total: 615 }, frontend: { covered: 413, total: 435 } });
  assert.match(text, /Back end.*94\.8%.*583 of 615/);
  assert.match(text, /Front end.*94\.9%.*413 of 435/);
});
