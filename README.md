# Carbon-Aware Energy

[![CI](https://github.com/Liqem/carbon-aware-energy/actions/workflows/ci.yml/badge.svg)](https://github.com/Liqem/carbon-aware-energy/actions/workflows/ci.yml)
![Back end coverage](https://img.shields.io/endpoint?url=https%3A%2F%2Fraw.githubusercontent.com%2FLiqem%2Fcarbon-aware-energy%2Fbadges%2Fbackend-coverage.json)
![Front end coverage](https://img.shields.io/endpoint?url=https%3A%2F%2Fraw.githubusercontent.com%2FLiqem%2Fcarbon-aware-energy%2Fbadges%2Ffrontend-coverage.json)

**A web app that shows when electricity in each Great Britain region is greenest, recommends the best time to run an appliance or charge an electric car, and measures how accurate the carbon forecasts really were.**

**Live demo: not currently hosted.** The free Azure database offer was refused on my student subscription and I chose not to pay for one (the full story is in [ADR 0008](docs/adr/0008-azure-deployment.md)). The app runs locally in a few minutes (see [Quick start](#quick-start)), and CI runs the same stack end to end on every push.

| Dashboard | Planner | Accuracy |
| --- | --- | --- |
| ![Dashboard with the 48 hour forecast chart](docs/images/dashboard.png) | ![Planner recommending the greenest two hour window](docs/images/planner.png) | ![Accuracy page](docs/images/accuracy.png) |

*Screenshots come from the end-to-end test setup, which replaces the NESO API with a local stand-in that returns fixed example numbers. They show the layout, not real grid data. The accuracy page shows "No data yet" because only one ingestion had run; the lead-time rows fill in as half-hourly data builds up.*

## Why I built this

Electricity from the grid is not equally clean all day. Wind and solar vary, so the same kettle, washing machine or EV charge can cause several times more CO2 at one hour than another. NESO publishes a free forecast of this, but nobody tells you whether to trust it. I wanted a small, real system that does something useful with that data and is honest about its limits, so it also records every forecast it sees and measures the error once the real value is known. It is also a project to practise what graduate energy and water software roles use: a typed API, a SQL database, a modern front end, automated tests and a CI pipeline.

## Features

- **Dashboard:** pick one of the 18 GB regions, see the current carbon intensity and a 48 hour forecast chart (an accessible SVG with a text summary and a data table).
- **Planner:** choose an appliance or EV charge and a deadline, get the greenest start time and the grams of CO2 saved against starting now.
- **Accuracy:** how far the provider's forecast was from what was measured, and how the forecasts this app stored compare at different lead times (0-1 h ahead up to 24-48 h). Regional forecasts have no measured values, so for regions the page shows how much a forecast was *revised*, and labels it as that rather than as accuracy.
- **Collection:** a scheduler (a background service locally, an Azure Function when deployed) stores a forecast snapshot every half hour so accuracy can be measured over time.
- **API:** documented with Swagger at `/swagger` when the API is running, with XML doc comments feeding the generated documentation.

## Architecture

```mermaid
flowchart LR
    NESO[NESO Carbon Intensity API] -->|forecasts and actuals| Ingest
    subgraph Backend [.NET 10 back end]
        Ingest[Ingestion service] --> DB[(SQL Server)]
        API[ASP.NET Core API] --> DB
        Func[Azure Function timer] -.->|same code| Ingest
    end
    Browser[Angular app] -->|/api| API
    API -->|serves built app| Browser
```

The API also serves the built Angular app, so the browser sees one origin and there is no CORS setup. Every fetch is stored as a snapshot with its lead time, which is what makes accuracy measurable later ([ADR 0003](docs/adr/0003-forecast-snapshot-table.md)).

## Tech stack, and why

| Choice | Why |
| --- | --- |
| C# and ASP.NET Core (.NET 10) | Typed, fast, and common in the energy and water sector. Minimal moving parts. |
| SQL Server and EF Core | Forecasts are relational time series I need to join and aggregate. See [ADR 0001](docs/adr/0001-sql-server-over-nosql.md). |
| Angular 22 and TypeScript | Standalone components and signals give a small, strictly typed front end. |
| Hand-drawn SVG chart | No chart library to audit for accessibility, and a 75 kB transferred bundle. |
| xUnit, Vitest, Playwright | One test tool per layer. See [docs/testing-strategy.md](docs/testing-strategy.md). |
| axe-core and Lighthouse | Accessibility and page load are checked automatically, not by eye. |
| GitHub Actions | Build, test, end-to-end, coverage and infrastructure checks on every PR. |
| Bicep and Azure Functions | Infrastructure as code and a scheduler, written and checked in CI but not deployed (see below). |

## Quick start

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download), Node.js 22 or newer, and a local SQL Server (SQL Server Express is fine). The default connection string uses Windows authentication against `localhost\SQLEXPRESS`; override it with the `ConnectionStrings__Sql` environment variable.

```powershell
dotnet tool restore
dotnet ef database update --project src/CarbonAware.Infrastructure
$env:Ingestion__ApiKey = "any-local-value"
$env:ASPNETCORE_URLS = "http://localhost:5099"
dotnet run --project src/CarbonAware.Api
```

In a second terminal, load the first forecasts, then start the front end:

```powershell
Invoke-RestMethod -Method Post http://localhost:5099/api/ingest -Headers @{ "X-Api-Key" = "any-local-value" }
cd web
npm install
npm start
```

Open http://localhost:4200. Swagger is at http://localhost:5099/swagger. To collect data automatically while the API runs, set `$env:Ingestion__BackgroundIntervalMinutes = "30"` before starting it.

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

Back end tests create and delete their own throwaway databases on the same SQL Server. Set `CARBONAWARE_TEST_SQL` to a connection string without a database name to use a different server.

```powershell
dotnet test                                   # domain, infrastructure, API and function tests
cd web; npm test -- --no-watch --coverage     # Angular component tests
```

End-to-end tests drive the real app in Chromium against the real API and database. Only the NESO API is replaced, by a small local stand-in with fixed numbers, so results never depend on the live service ([ADR 0007](docs/adr/0007-end-to-end-testing-and-page-load.md)).

```powershell
cd web; npm ci; npm run build; cd ..
cd e2e; npm ci; npx playwright install chromium
npm run e2e                                   # recreates the CarbonAwareE2E database, then runs Playwright
npm run perf                                  # Lighthouse page load, written to e2e/perf-results/
npm run screenshots                           # regenerates the images in docs/images
```

## Results

Every figure below was measured, and [docs/metrics.md](docs/metrics.md) says when and how. Nothing is estimated.

| What | Result |
| --- | --- |
| Back end tests | 107 (37 domain, 20 infrastructure, 43 API, 7 scheduler function) |
| Back end line coverage | 97.2% (525 of 540 lines; migrations, generated code and test helpers excluded) |
| Front end tests and coverage | 55 tests, 95.1% (424 of 446 lines) |
| End-to-end tests (Chromium) | 27, including 4 automated accessibility checks (axe, WCAG 2.1 A and AA) |
| Page load on GitHub's runner (Lighthouse, median of 3, simulated phone on slow 4G) | Performance 95 to 96, accessibility 100, layout shift 0.000 on all three pages |
| Layout shift before fixing it | 0.630 on the Accuracy page (performance 65), found by Lighthouse and fixed |
| Initial bundle | 274.79 kB raw, 75.24 kB transferred |
| Provider forecast error, GB national, 7 days | 10.6 gCO2/kWh mean absolute error (7.6%), over 335 half hours, measured 2026-12-03 |
| Ingestion run | 1,746 regional forecasts (18 regions by 97 periods) in about 3 seconds |
| Cost | 0 pounds. Nothing is deployed and nothing was billed. |

## Project structure

```
src/
  CarbonAware.Domain/          Regions, forecast snapshots, best-window finder (no dependencies)
  CarbonAware.Infrastructure/  EF Core, NESO client, ingestion, accuracy and forecast readers
  CarbonAware.Api/             ASP.NET Core API, Swagger, serves the built web app
  CarbonAware.Functions/       Azure Functions timer that runs the same ingestion
tests/                         xUnit projects for each of the above, plus shared SQL test support
web/                           Angular app (dashboard, planner, accuracy, chart)
e2e/                           Playwright tests, NESO stub, Lighthouse runs, screenshot script
tools/coverage/                Merges Cobertura and Clover reports and writes the coverage badges
infra/                         Bicep template and SQL access script
docs/                          ADRs, testing strategy, deployment guide, metrics
```

## Limitations and future work

- **Not hosted.** The Bicep, the function and the manual deploy workflow pass CI but have never run end to end in Azure. The Bicep function plan failed on my subscription with an error I did not resolve ([ADR 0008](docs/adr/0008-azure-deployment.md)). Deploying needs a subscription where the free SQL offer works, or about 4 pounds a month for the Basic tier.
- **Per-lead-time accuracy needs data.** It only means something after days of half-hourly ingestion, and the page says "No data yet" until then. I have not quoted lead-time figures because I do not have enough samples yet.
- **Regions have no measured values.** NESO publishes actuals nationally only, so regional accuracy cannot be measured, only forecast revision.
- **Forecasts are estimates.** The recommendation is the best window in the latest forecast, which will change.
- **Future work:** deploy it, add a history view per region, and compare the provider's forecast with a simple baseline to see whether it beats "same as yesterday".

## How I used AI

I built this with Claude Code, working one milestone at a time (issue, branch, tests first, pull request) and asking it to explain every decision so I could understand each line.

**What I delegated:** writing first drafts of code and tests, the CI workflows, the Bicep template and the documentation, and running measurements.

**What I checked:** every pull request before merging, whether the tests actually fail when the code is wrong, every figure against the tool that produced it, and each decision that cost money or was hard to undo, which the AI had to ask me about first.

**Bugs found in AI output (and fixed):**

- **Coverage double counting.** The coverage tool merged reports by file name, but each test project printed names relative to a different root, so files were counted more than once and coverage was understated. Found by cross-checking with a second script. The old history rows are labelled in [docs/metrics.md](docs/metrics.md) rather than rewritten.
- **Layout shift and low contrast.** Lighthouse showed the Accuracy page shifting as sections loaded one by one (layout shift 0.630) and a badge with poor contrast. Fixed by showing one loading state and fixing the colours. A first attempt at a sticky footer caused a new shift and was reverted.
- **Stale static files broke API tests.** Tests failed whenever a built front end existed. Fixed by running the test host in the Production environment.
- **A README damaged by a string replace.** A scripted edit duplicated half the file. Fixed by rebuilding it, and I now check headings after scripted edits.
- **A wrong cloud assumption.** The design assumed UK South and the free SQL offer; neither was available on a student subscription. Recorded honestly rather than hidden.
- **A destructive command run despite a failed safety check.** An empty Azure resource group was deleted after its guard command failed on shell quoting. It was empty and was disclosed straight away, but it is why destructive commands now get their targets listed first.

## Documentation

- [Architecture decision records](docs/adr)
- [Testing strategy](docs/testing-strategy.md)
- [Project metrics](docs/metrics.md)
- [Deployment guide](docs/deployment.md)
- [Changelog](CHANGELOG.md)

## Licence

[MIT](LICENSE)
