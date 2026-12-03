// Usage: node tools/coverage/cli.mjs <cobertura-folder> <clover-file> <output-folder>
// Writes backend-coverage.json and frontend-coverage.json (shields.io endpoint badges) and prints a
// markdown summary, which CI appends to the job summary.
import { mkdirSync, readFileSync, readdirSync, statSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';
import { badge, cloverLines, coberturaLines, formatSummary, percent } from './coverage.mjs';

const [coberturaDir, cloverFile, outDir] = process.argv.slice(2);
if (!coberturaDir || !cloverFile || !outDir) {
  console.error('Usage: node tools/coverage/cli.mjs <cobertura-folder> <clover-file> <output-folder>');
  process.exit(2);
}

function findReports(dir) {
  return readdirSync(dir).flatMap((name) => {
    const path = join(dir, name);
    if (statSync(path).isDirectory()) return findReports(path);
    return name === 'coverage.cobertura.xml' ? [path] : [];
  });
}

const reports = findReports(coberturaDir);
if (reports.length === 0) {
  console.error(`No coverage.cobertura.xml files found under ${coberturaDir}`);
  process.exit(1);
}

const backend = coberturaLines(reports.map((path) => readFileSync(path, 'utf8')));
const frontend = cloverLines(readFileSync(cloverFile, 'utf8'));

mkdirSync(outDir, { recursive: true });
writeFileSync(join(outDir, 'backend-coverage.json'), JSON.stringify(badge('back end coverage', percent(backend.covered, backend.total))));
writeFileSync(join(outDir, 'frontend-coverage.json'), JSON.stringify(badge('front end coverage', percent(frontend.covered, frontend.total))));
console.log(formatSummary({ backend, frontend }));
