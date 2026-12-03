# Project metrics

Real numbers only. Each row says when and how it was measured. Nothing here is estimated.

| Metric | Value | Measured | How |
| --- | --- | --- | --- |
| Automated tests, back end | 89 | End of M4 | `dotnet test` (37 domain, 20 infrastructure, 32 API) |
| Automated tests, front end | 52 | End of M4 | `npm test` in `web/` (Vitest) |
| Line coverage, back end (migrations and test helpers excluded) | 94.8% (583 of 615 lines) | End of M4 | Coverlet, all test projects merged |
| Line coverage, front end | 94.9% (413 of 435 lines) | End of M4 | `npm test -- --no-watch --coverage` (V8) |
| Initial JavaScript and CSS, production build | 274.74 kB raw, 75.23 kB transferred (compressed) | End of M4 | `ng build`, "Initial total" line |
| Rows stored per ingestion run | 1,746 regional forecasts | 2026-12-03 | Live run, 18 regions by 97 periods |
| Ingestion run time | about 3 seconds | 2026-12-03 | Live run against the real API and local SQL Server Express |
| Provider forecast error vs actual, GB national | 10.6 gCO2/kWh mean absolute error, 7.6% mean absolute percent error, over 335 half hours (7 days) | 2026-12-03 19:39 | `GET /api/accuracy/national?days=7` against the live API |
| Forecast error by lead time | not yet quoted | | Only 3 samples in the 0-1 h bucket so far, other buckets empty. Needs days of half-hourly ingestion (scheduler, M6) |
| Page load time | not yet measured | | Needs Lighthouse (M5) |

## History

| Milestone | Tests | Line coverage |
| --- | --- | --- |
| M1 | 18 | 90.1% back end (192 of 213) |
| M2 | 49 | 92.9% back end (408 of 439) |
| M3 | 89 (49 back end, 40 front end) | 92.9% back end, 95.9% front end |
| M4 | 141 (89 back end, 52 front end) | 94.8% back end, 94.9% front end |

## How to reproduce

```powershell
dotnet test --collect:"XPlat Code Coverage" --results-directory artifacts/test-results
cd web
npm test -- --no-watch --coverage
npm run build
```
