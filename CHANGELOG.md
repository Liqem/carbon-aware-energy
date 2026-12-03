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

### Fixed
- Missing required query values (`regionId`, `durationMinutes`) now return 400 instead of being treated as 0.
- Ingestion no longer fails on a second run when the API's first national period starts before the requested window.
