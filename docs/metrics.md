# Project metrics

Real numbers only. Each row says when and how it was measured. Nothing here is estimated.

| Metric | Value | Measured | How |
| --- | --- | --- | --- |
| Automated tests, back end | 49 | End of M2 | `dotnet test` (19 domain, 10 infrastructure, 20 API) |
| Automated tests, front end | 40 | End of M3 | `npm test` in `web/` (Vitest) |
| Line coverage, back end (migrations and test helpers excluded) | 92.9% (408 of 439 lines) | End of M2 | Coverlet, all test projects merged |
| Line coverage, front end | 95.9% (281 of 293 lines) | End of M3 | `npm test -- --no-watch --coverage` (V8) |
| Initial JavaScript and CSS, production build | 274.46 kB raw, 75.25 kB transferred (compressed) | End of M3 | `ng build`, "Initial total" line |
| Rows stored per ingestion run | 1,746 regional forecasts | 2026-12-03 | Live run, 18 regions by 97 periods |
| Ingestion run time | about 3 seconds | 2026-12-03 | Live run against the real API and local SQL Server Express |
| National forecast error (MAE, MAPE) | not yet measured | | Needs several days of stored data (M4) |
| Page load time | not yet measured | | Needs Lighthouse (M5) |

## History

| Milestone | Tests | Line coverage |
| --- | --- | --- |
| M1 | 18 | 90.1% back end (192 of 213) |
| M2 | 49 | 92.9% back end (408 of 439) |
| M3 | 89 (49 back end, 40 front end) | 92.9% back end, 95.9% front end |

## How to reproduce

```powershell
dotnet test --collect:"XPlat Code Coverage" --results-directory artifacts/test-results
cd web
npm test -- --no-watch --coverage
npm run build
```
