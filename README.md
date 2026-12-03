# Carbon-Aware Energy

[![CI](https://github.com/Liqem/carbon-aware-energy/actions/workflows/ci.yml/badge.svg)](https://github.com/Liqem/carbon-aware-energy/actions/workflows/ci.yml)
![Back end coverage](https://img.shields.io/endpoint?url=https%3A%2F%2Fraw.githubusercontent.com%2FLiqem%2Fcarbon-aware-energy%2Fbadges%2Fbackend-coverage.json)
![Front end coverage](https://img.shields.io/endpoint?url=https%3A%2F%2Fraw.githubusercontent.com%2FLiqem%2Fcarbon-aware-energy%2Fbadges%2Ffrontend-coverage.json)

A web app that shows when electricity in each Great Britain region is greenest, recommends the best time to run appliances or charge an electric car, and measures how accurate the carbon forecasts were.

> Work in progress. The full README (live demo, screenshots, architecture diagram, results table) is written in the final milestone.

## Planned stack

C# .NET API, Angular (TypeScript), SQL Server, Playwright end-to-end tests, GitHub Actions, Azure.

## Data source

[NESO Carbon Intensity API](https://carbonintensity.org.uk) (free, no sign-up). See [docs/api-spike.md](docs/api-spike.md) for what was verified against the live API.

## Running the API locally

You need the .NET 10 SDK and a local SQL Server (SQL Server Express works). The default connection string in `appsettings.json` uses Windows authentication against `localhost\SQLEXPRESS`. Override it with the `ConnectionStrings__Sql` environment variable. See `src/CarbonAware.Api/appsettings.Example.json` for the settings that exist.

```powershell
dotnet tool restore
dotnet ef database update --project src/CarbonAware.Infrastructure
$env:Ingestion__ApiKey = "any-local-value"
dotnet run --project src/CarbonAware.Api
```

Then load some data and open Swagger at the URL the app prints, plus `/swagger`:

```powershell
Invoke-RestMethod -Method Post http://localhost:5000/api/ingest -Headers @{ "X-Api-Key" = "any-local-value" }
```

| Endpoint | Purpose |
| --- | --- |
| `GET /api/regions` | The 18 regions |
| `GET /api/regions/{id}/forecast?hours=24` | Latest stored forecast, up to 48 hours |
| `GET /api/recommendations?regionId=13&durationMinutes=120&powerKw=7` | Greenest window, with CO2 saved if power is given |
| `GET /api/accuracy/national?days=7` | Provider forecast error vs actual, and our stored forecasts by lead time |
| `GET /api/accuracy/revisions?regionId=13&days=7` | How much earlier regional forecasts later changed (not accuracy) |
| `POST /api/ingest` | Fetch and store the latest forecasts (needs `X-Api-Key`) |
| `GET /health` | Database health |

To collect data automatically while the API runs, set `$env:Ingestion__BackgroundIntervalMinutes = "30"`. It is off by default. Per-lead-time accuracy needs days of half-hourly data before it means much, and the page says "No data yet" until then.

## Running the web app locally

You need Node.js 22 or newer. With the API running on port 5099 (see above, using `$env:ASPNETCORE_URLS = "http://localhost:5099"`):

```powershell
cd web
npm install
npm start
```

Open http://localhost:4200. The dev server forwards `/api` requests to the API through `web/proxy.conf.json`, so no CORS setup is needed.

| Page | What it does |
| --- | --- |
| Dashboard | Pick a region, see the current carbon intensity and a 48 hour forecast chart |
| Planner | Choose an appliance or EV charge and a deadline, get the greenest start time and the CO2 saved |

## Deploying to Azure

The app is designed to run on Azure's free tiers with no stored secrets: a free App Service plan, the Azure SQL free offer, and an Azure Functions timer that fetches new forecasts every 6 hours. See [docs/deployment.md](docs/deployment.md) for the steps, the cost table and how to remove everything, and [ADR 0008](docs/adr/0008-azure-deployment.md) for why ingestion is every 6 hours rather than every 30 minutes.

## Running the tests (so far)

You need the .NET 10 SDK and a local SQL Server (the tests create and delete their own throwaway databases). By default they connect to `localhost\SQLEXPRESS` with Windows authentication. To use another server, set `CARBONAWARE_TEST_SQL` to a connection string without a database name.

```powershell
dotnet test
cd web
npm test -- --no-watch
```

## Documentation

- [Architecture decision records](docs/adr)
- [Project metrics](docs/metrics.md)

## Licence

[MIT](LICENSE)

## Deploying to Azure

The app is designed to run on Azure's free tiers with no stored secrets: a free App Service plan, the Azure SQL free offer, and an Azure Functions timer that fetches new forecasts every 6 hours. See [docs/deployment.md](docs/deployment.md) for the steps, the cost table and how to remove everything, and [ADR 0008](docs/adr/0008-azure-deployment.md) for why ingestion is every 6 hours rather than every 30 minutes.

## Running the tests

```powershell
dotnet test                                   # domain, infrastructure and API tests (needs SQL Server)
cd web; npm test -- --no-watch --coverage     # Angular component tests
```

End-to-end tests drive the real app in Chromium. They start the API and a small local stand-in for the NESO API with fixed numbers (see [ADR 0007](docs/adr/0007-end-to-end-testing-and-page-load.md)), so results never depend on the live service.

```powershell
cd web; npm ci; npm run build; cd ..
cd e2e; npm ci; npx playwright install chromium
npm run e2e                                   # recreates the CarbonAwareE2E database, then runs Playwright
npm run perf                                  # Lighthouse page load, written to e2e/perf-results/
```

Set `E2E_SQL` to use a different SQL Server. The default is local SQL Server Express. See [docs/testing-strategy.md](docs/testing-strategy.md) for what each layer proves.

The built app is also served by the API itself, so after `npm run build` in `web/` and `npm run web:copy` in `e2e/`, the whole app is available at the API's address.