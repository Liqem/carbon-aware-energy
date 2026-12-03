# Project metrics

Real numbers only. Each row says when and how it was measured. Nothing here is estimated.

| Metric | Value | Measured | How |
| --- | --- | --- | --- |
| Automated tests | 49 | End of M2 | `dotnet test` (19 domain, 10 infrastructure, 20 API) |
| Line coverage (production code, migrations and test helpers excluded) | 92.9% (408 of 439 lines) | End of M2 | Coverlet, all test projects merged |
| Rows stored per ingestion run | 1,746 regional forecasts | 2026-12-03 | Live run, 18 regions by 97 periods |
| Ingestion run time | about 3 seconds | 2026-12-03 | Live run against the real API and local SQL Server Express |
| National forecast error (MAE, MAPE) | not yet measured | | Needs several days of stored data (M4) |
| Page load time | not yet measured | | Needs the front end (M3) and Lighthouse (M5) |

## History

| Milestone | Tests | Line coverage |
| --- | --- | --- |
| M1 | 18 | 90.1% (192 of 213) |
| M2 | 49 | 92.9% (408 of 439) |

## How to reproduce

```powershell
dotnet test --collect:"XPlat Code Coverage" --results-directory artifacts/test-results
```
