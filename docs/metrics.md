# Project metrics

Real numbers only. Each row says when and how it was measured. Nothing here is estimated.

| Metric | Value | Measured | How |
| --- | --- | --- | --- |
| Automated tests, back end | 107 | End of M6 | `dotnet test` (37 domain, 20 infrastructure, 43 API, 7 scheduler function) |
| Automated tests, front end | 55 | End of M6 | `npm test` in `web/` (Vitest) |
| Line coverage, back end (migrations, generated code, test helpers and the Functions host entry point excluded) | 97.2% (525 of 540 lines) | End of M6 | Coverlet, all test projects merged by full file path (`tools/coverage`) |
| Line coverage, front end | 95.1% (424 of 446 lines) | End of M6 | `npm test -- --no-watch --coverage` (V8) |
| Initial JavaScript and CSS, production build | 274.79 kB raw, 75.24 kB transferred (compressed) | End of M6 | `ng build`, "Initial total" line |
| Rows stored per ingestion run | 1,746 regional forecasts | 2026-12-03 | Live run, 18 regions by 97 periods |
| Ingestion run time | about 3 seconds | 2026-12-03 | Live run against the real API and local SQL Server Express |
| Provider forecast error vs actual, GB national | 10.6 gCO2/kWh mean absolute error, 7.6% mean absolute percent error, over 335 half hours (7 days) | 2026-12-03 19:39 | `GET /api/accuracy/national?days=7` against the live API |
| Forecast error by lead time | not yet quoted | | Only 3 samples in the 0-1 h bucket so far, other buckets empty. Needs days of half-hourly ingestion (scheduler, M6) |
| Automated tests, end to end | 27 | End of M5 | `npm run e2e` in `e2e/` (Playwright, Chromium): 5 dashboard, 5 planner, 4 accuracy, 6 navigation and hosting, 4 accessibility, 3 layout stability |
| Automated tests, tooling | 24 | End of M6 | `node --test` (7 NESO stub, 13 coverage tool) and Playwright (4 median helper) |
| Page load, Lighthouse, Dashboard | Performance 92, accessibility 100, LCP 3109 ms, FCP 609 ms, TBT 171 ms, CLS 0.000, 289 kB transferred | 2026-12-03 | `npm run perf`, median of 3 runs, simulated phone on slow 4G, local machine |
| Page load, Lighthouse, Planner | Performance 94, accessibility 100, LCP 2738 ms, FCP 609 ms, TBT 156 ms, CLS 0.000, 285 kB transferred | 2026-12-03 | as above |
| Page load, Lighthouse, Accuracy | Performance 91, accessibility 100, LCP 2997 ms, FCP 612 ms, TBT 203 ms, CLS 0.000, 285 kB transferred | 2026-12-03 | as above |

## History

| Milestone | Tests | Line coverage |
| --- | --- | --- |
| M1 | 18 | 90.1% back end (192 of 213) |
| M2 | 49 | 92.9% back end (408 of 439) |
| M3 | 89 (49 back end, 40 front end) | 92.9% back end, 95.9% front end |
| M4 | 141 (89 back end, 52 front end) | 94.8% back end, 94.9% front end |
| M5 | 202 (100 back end, 55 front end, 27 end to end, 20 tooling) | 94.9% back end, 95.1% front end |
| M6 | 213 (107 back end, 55 front end, 27 end to end, 24 tooling) | 97.2% back end, 95.1% front end |

### A correction to the back end coverage history

Until M6 the back end percentages above (M1 to M5) came from a merge that identified files by the name each Coverlet report printed. Coverlet prints names relative to a different root in each test project, so some files were counted more than once, with different results in each copy. That inflated the number of lines and **understated** coverage. In M6 the tool was fixed to join each name to its report's source root before merging, with tests for it. Cross-checked by a second, independent script on the same reports: 525 of 540 lines. The old rows are left as they were measured. They cannot be recomputed because the old reports no longer exist, so treat them as lower bounds.

## How to reproduce

```powershell
dotnet test --collect:"XPlat Code Coverage" --results-directory artifacts/test-results
cd web
npm test -- --no-watch --coverage
npm run build
```

## Lighthouse before and after the M5 fixes

The first Lighthouse run found real problems. Same machine, same settings, median of 3 runs.

| Page | Layout shift (CLS) before | after | Accessibility before | after | Performance before | after |
| --- | --- | --- | --- | --- | --- | --- |
| Dashboard | 0.110 | 0.000 | 96 | 100 | 95 | 92 |
| Planner | 0.145 | 0.000 | 100 | 100 | 92 | 94 |
| Accuracy | 0.630 | 0.000 | 100 | 100 | 65 | 91 |

Reading this honestly:

- Layout shift is gone and the Accuracy score rose by 26 points.
- The Dashboard performance score went down by 3 points. Largest Contentful Paint is now the real forecast content (about 3 seconds on the simulated slow phone). Before, Lighthouse measured the "Loading..." message as the largest paint, which flattered the number at 610 ms. The new figure is the more truthful one.
- Improving it further (for example by sending the first forecast with the page) is listed under future work.
- Numbers from CI runners differ from this local machine, which is why the CI figures are listed below. They are the ones to quote.

### The same run on GitHub's CI runner (2026-12-03, median of 3, same settings)

| Page | Performance | Accessibility | Best practices | FCP | LCP | TBT | CLS | Transfer |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Dashboard | 95 | 100 | 100 | 607 ms | 2982 ms | 50 ms | 0.000 | 289 kB |
| Planner | 96 | 100 | 100 | 603 ms | 2809 ms | 25 ms | 0.000 | 285 kB |
| Accuracy | 96 | 100 | 100 | 606 ms | 2821 ms | 29 ms | 0.000 | 285 kB |

## Azure cost

Nothing is deployed, so nothing has been billed. The first deployment attempt (2026-12-03) ran on an Azure for Students subscription with the spending limit on and no card attached. It was stopped before any paid resource was created. See the outcome section of [ADR 0008](adr/0008-azure-deployment.md). No hosted-performance figures exist, and none are claimed.
