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

### Fixed
- Ingestion no longer fails on a second run when the API's first national period starts before the requested window.
