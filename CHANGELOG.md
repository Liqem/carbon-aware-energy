# Changelog

All notable changes to this project are recorded here.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

## [Unreleased]

### Added
- Repository foundations: licence, editor config, CI skeleton, issue and pull request templates.
- Architecture decision records 0001 and 0002.
- Notes from the NESO Carbon Intensity API spike (`docs/api-spike.md`).
- Domain model: regions, forecast snapshots, national actuals, half-hour slot arithmetic.
- `NesoClient` for the regional 48 hour forecast and national actuals.
- EF Core model, first migration, 18 seeded regions.
- `IngestionService`: idempotent half-hourly ingestion with national actual upserts.
- ADR 0003 (snapshot table design) and `docs/metrics.md`.
- CI runs integration tests against a SQL Server service container and uploads coverage.

- `BestWindowFinder` recommendation engine.
- ASP.NET Core API: `GET /api/regions`, `GET /api/regions/{id}/forecast`, `GET /api/recommendations`, `POST /api/ingest`, `GET /health`.
- Swagger UI at `/swagger` with XML doc comments.
- ADR 0004 (API design, recommendation rules, ingest security) and `appsettings.Example.json`.
- Angular front end in `web/`: dashboard (region picker, current intensity, 48 hour chart) and planner (appliance presets, recommended window, CO2 saved).
- Accessible hand-drawn SVG chart with text summary, tooltips and data table.
- ADR 0005 (front end approach).
- CI frontend job runs formatting check, production build and tests with coverage.
- Accuracy API: `GET /api/accuracy/national` and `GET /api/accuracy/revisions`, with `AccuracyCalculator` and `AccuracyReader`.
- Accuracy page in the Angular app, with sample counts, low-sample warnings and "No data yet" for empty buckets.
- Optional background ingestion (`Ingestion:BackgroundIntervalMinutes`) and a 7 day national actuals look-back.
- ADR 0006 (accuracy API and page).
- The API serves the built Angular app (single origin) with fallback to `index.html` for client routes.
- `Neso:BaseUrl` setting so end-to-end tests can use a local NESO stub.
- Playwright end-to-end tests (`e2e/`), including axe accessibility checks and a layout stability check.
- Lighthouse page-load measurement (`npm run perf`) with median of 3 runs.
- `tools/coverage`: line coverage summary and README badge files, published to a `badges` branch from `main`.
- CI job for end-to-end tests and Lighthouse, and a coverage summary job.
- ADR 0007 and `docs/testing-strategy.md`.

- Azure Functions timer (`src/CarbonAware.Functions`) that runs ingestion on a schedule (default every 6 hours) using the same ingestion code as the API.
- Bicep infrastructure (`infra/main.bicep`): free App Service plan, Azure SQL free offer set to auto-pause, Flex Consumption function app, managed identities and no stored secrets. Compiled and linted in CI.
- Manual deploy workflow using OpenID Connect, with a smoke test.
- ADR 0008 and `docs/deployment.md` (setup, cost, monitoring, removal).
### Changed
- README rewritten for a two minute read: screenshots, architecture diagram, results table, limitations and a How I used AI section. Added `npm run screenshots` in `e2e/`.
- Azure deployment was attempted and stopped: the student subscription's region limits and the refused free SQL offer meant no live demo. The README, ADR 0008 and the deployment guide now say so plainly, and the Bicep location is no longer assumed to be UK South.

### Fixed
- Coverage tool counted some files more than once because Coverlet reports name files relative to different roots. It now resolves full paths (see docs/metrics.md).
- Accuracy page layout shifted up to 0.63 while loading. Sections now appear together, old figures stay while refreshing, and the footer starts below the first screen.
- White text on the orange "high" band failed the colour contrast standard. It now uses dark text.
- The scrollable forecast table could not be reached with a keyboard. It is now a focusable, labelled region.
- API tests no longer depend on what is in the project's `wwwroot` (they run in Production, like the deployed app).- Missing required query values (`regionId`, `durationMinutes`) now return 400 instead of being treated as 0.
- Ingestion no longer fails on a second run when the API's first national period starts before the requested window.

