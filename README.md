# Carbon-Aware Energy

[![CI](https://github.com/Liqem/carbon-aware-energy/actions/workflows/ci.yml/badge.svg)](https://github.com/Liqem/carbon-aware-energy/actions/workflows/ci.yml)
![Back end coverage](https://img.shields.io/endpoint?url=https%3A%2F%2Fraw.githubusercontent.com%2FLiqem%2Fcarbon-aware-energy%2Fbadges%2Fbackend-coverage.json)
![Front end coverage](https://img.shields.io/endpoint?url=https%3A%2F%2Fraw.githubusercontent.com%2FLiqem%2Fcarbon-aware-energy%2Fbadges%2Ffrontend-coverage.json)

A web app that shows when electricity in each Great Britain region is greenest, recommends the best time to run an appliance or charge an electric car, and measures how accurate the carbon forecasts actually were.

Built with C# and .NET 10, Angular, SQL Server and Playwright, with CI on GitHub Actions. Data comes from the free [NESO Carbon Intensity API](https://carbonintensity.org.uk).

## What it does

- **Dashboard.** Pick one of the 18 regions and see the current carbon intensity and a 48 hour forecast chart. The chart is hand-drawn SVG with a text summary, tooltips and a keyboard-reachable data table.
- **Planner.** Choose an appliance (or an EV charge), how long it runs and a deadline. It returns the greenest start time and how much CO2 that avoids compared with starting now.
- **Accuracy.** Compares the provider's forecast with what was later measured, and shows how much regional forecasts get revised as the time approaches. Where there is not enough data yet, it says "No data yet" instead of showing a number.

### Screenshots

These were captured against a local stand-in for the NESO API that serves fixed test numbers (the same one the end-to-end tests use), so the values are test data, not real forecasts.

![Dashboard](docs/images/dashboard.png)

![Planner](docs/images/planner.png)

![Accuracy](docs/images/accuracy.png)

## How it works

```mermaid
flowchart LR
    NESO["NESO Carbon Intensity API"] -->|"half-hourly forecasts and national actuals"| Ingest["IngestionService (idempotent)"]
    Ingest --> DB[("SQL Server: forecast snapshots, actuals, regions")]
    DB --> API["ASP.NET Core API"]
    API --> Web["Angular app"]
    Scheduler["Any scheduler"] -->|"POST /api/ingest with X-Api-Key"| API
```

The solution is split into `Domain` (pure rules), `Infrastructure` (EF Core, the NESO client, ingestion) and `Api`, each with its own test project, plus the Angular app in `web/` and Playwright tests in `e2e/`.

### Design decisions worth knowing

Each decision has an [architecture decision record](docs/adr).

- **Store every fetch as a snapshot with its lead time** ([ADR 0003](docs/adr/0003-forecast-snapshot-table.md)). This is what makes it possible to ask how good a forecast made 6 hours ahead was.
- **Be honest about what can be measured** ([ADR 0002](docs/adr/0002-measuring-forecast-accuracy.md)). Actual values are published only for the national series, so regional numbers are labelled "forecast revision", not accuracy.
- **The recommendation is a pure function** ([ADR 0004](docs/adr/0004-api-design-and-ingest-security.md)). `BestWindowFinder` picks the contiguous run of half hours with the lowest average intensity that finishes by the deadline. Ties go to the earliest window, and a window that spans missing data is never recommended.
- **Ingestion is an HTTP endpoint protected by an API key,** so any scheduler can trigger it, including free tiers that sleep when idle.
- **Real dependencies where it is cheap, fakes only for what is not controlled** ([testing strategy](docs/testing-strategy.md)). Tests run against a real SQL Server and a real Chromium. Only the NESO API is faked.

## Results

Real numbers only. Each is recorded with how and when it was measured in [docs/metrics.md](docs/metrics.md).

| Measure | Result |
| --- | --- |
| Automated tests | 202 (100 back end, 55 front end, 27 end to end, 20 tooling) |
| Line coverage | 94.9% back end (599 of 631 lines), 95.1% front end (424 of 446 lines) |
| Provider forecast error vs measured, GB national | 10.6 gCO2/kWh mean absolute error, 7.6% mean absolute percentage error, over 335 half hours (7 days) |
| Lighthouse (simulated phone, slow 4G, median of 3) | Performance 91 to 94 and accessibility 100 on all three pages, layout shift 0.000 |
| Initial JavaScript and CSS | 274.79 kB raw, 75.24 kB compressed |

The end-to-end layer found three real defects that unit tests could not: a layout shift of up to 0.63 on the Accuracy page, white text on the orange "high" band that failed the contrast standard, and a scrollable table that a keyboard could not reach. All three are fixed. Details are in the [testing strategy](docs/testing-strategy.md).

Forecast error by lead time is not quoted yet. It needs several days of half-hourly ingestion before the buckets mean anything.

## Status

Working locally with a full test suite and CI. Not yet done:

- Deployment to Azure, so there is no live demo link yet.
- A scheduled ingestion job. Locally you can enable a background timer with `Ingestion__BackgroundIntervalMinutes`.
- Browsers other than Chromium are not verified.

## Running it locally

You need the .NET 10 SDK, Node.js 22 or newer, and a local SQL Server (SQL Server Express works).

**API.** The default connection string in `appsettings.json` uses Windows authentication against `localhost\SQLEXPRESS`. Override it with the `ConnectionStrings__Sql` environment variable. See `src/CarbonAware.Api/appsettings.Example.json` for the settings that exist.

```powershell
dotnet tool restore
dotnet ef database update --project src/CarbonAware.Infrastructure
$env:Ingestion__ApiKey = "any-local-value"
$env:ASPNETCORE_URLS = "http://localhost:5099"
dotnet run --project src/CarbonAware.Api
```

Load some data, then open Swagger at `/swagger`:

```powershell
Invoke-RestMethod -Method Post http://localhost:5099/api/ingest -Headers @{ "X-Api-Key" = "any-local-value" }
```

**Web app.** With the API running on port 5099:

```powershell
cd web
npm install
npm start
```

Open http://localhost:4200. The dev server forwards `/api` to the API through `web/proxy.conf.json`, so no CORS setup is needed.

| Endpoint | Purpose |
| --- | --- |
| `GET /api/regions` | The 18 regions |
| `GET /api/regions/{id}/forecast?hours=24` | Latest stored forecast, up to 48 hours |
| `GET /api/recommendations?regionId=13&durationMinutes=120&powerKw=7` | Greenest window, with CO2 saved if power is given |
| `GET /api/accuracy/national?days=7` | Provider forecast error vs actual, and our stored forecasts by lead time |
| `GET /api/accuracy/revisions?regionId=13&days=7` | How much earlier regional forecasts later changed (not accuracy) |
| `POST /api/ingest` | Fetch and store the latest forecasts (needs `X-Api-Key`) |
| `GET /health` | Database health |

## Running the tests

```powershell
dotnet test                                   # domain, infrastructure and API tests (needs SQL Server)
cd web; npm test -- --no-watch --coverage     # Angular component tests
```

The tests create and delete their own throwaway databases. To use a different SQL Server, set `CARBONAWARE_TEST_SQL` to a connection string without a database name.

End-to-end tests drive the real app in Chromium. They start the API and a small local stand-in for the NESO API with fixed numbers (see [ADR 0007](docs/adr/0007-end-to-end-testing-and-page-load.md)), so results never depend on the live service.

```powershell
cd web; npm ci; npm run build; cd ..
cd e2e; npm ci; npx playwright install chromium
npm run e2e                                   # recreates the CarbonAwareE2E database, then runs Playwright
npm run perf                                  # Lighthouse page load, written to e2e/perf-results/
```

Set `E2E_SQL` to use a different SQL Server. The built app is also served by the API itself, so after `npm run build` in `web/` and `npm run web:copy` in `e2e/`, the whole app is available at the API's address.

## Documentation

- [Architecture decision records](docs/adr)
- [Testing strategy](docs/testing-strategy.md)
- [Project metrics](docs/metrics.md)
- [NESO API spike notes](docs/api-spike.md)

## Data and licence

Carbon intensity data is from the [NESO Carbon Intensity API](https://carbonintensity.org.uk). Forecasts are estimates and change as the day gets closer. Code is released under the [MIT licence](LICENSE).
