# 0006. Accuracy API and page: what is measured, and what is not

Date: 2026-12-03. Status: accepted.

## Context

ADR 0002 decided how forecast accuracy is defined. Milestone 4 turns that into an API and a page. The risk is a page that looks impressive but quietly overstates what the data shows, because the database only holds a few days of snapshots.

## Decisions

1. **Three separate figures, each labelled for what it is.**
   - *Provider forecast vs actual:* the forecast the provider published for each past half hour, compared with the actual. One overall figure, because the lead time of those forecasts is not known.
   - *National error by lead time:* our own stored GB-wide snapshots (region 18) compared with actuals, grouped into lead-time buckets (0-1 h, 1-3 h and so on).
   - *Regional revisions:* how much an earlier regional forecast later changed. There is no regional actual, so this is shown as "revision" and the page says it is not a measure of accuracy.
2. **Missing data is `null`, never 0.** A bucket with no samples returns `null` figures and the page says "No data yet". Zero would read as a perfect forecast.
3. **Every figure carries its sample size.** Buckets with fewer than 30 samples are flagged "only N" on the page, because a handful of points can mislead.
4. **Pure calculator.** `AccuracyCalculator` takes pairs of (forecast, actual) and returns summaries. It has no database or clock, so it is tested with plain numbers. `AccuracyReader` is the only part that queries SQL.
5. **Fixed window ending at the last whole half hour.** The window is `[Floor(now) - days, Floor(now))`, so repeated requests in the same half hour give the same answer and the unfinished half hour is never compared.
6. **Input limits.** `days` must be 1 to 14 and `regionId` 1 to 18, and both are required. Missing values return 400 rather than defaulting.
7. **Optional background ingestion.** `IngestionBackgroundService` runs ingestion on a `PeriodicTimer` when `Ingestion:BackgroundIntervalMinutes` is above 0. It is off by default so tests and local runs never call the real API unexpectedly. It lets a developer accumulate data locally. The hosted scheduler is decided in milestone 6.
8. **Seven day national look-back.** Each ingestion run now fetches the last 7 days of national actuals, so the provider forecast comparison has data from the first run.

## Alternatives considered

- **Showing one blended accuracy number.** Simpler, but it would mix forecasts made 30 minutes ahead with ones made 12 hours ahead and hide the very thing a user needs to know.
- **Treating the lead 0 regional forecast as the actual.** It would give regional "accuracy", but it is a forecast, not a measurement, so the number would be circular.
- **Filling empty buckets with 0 or an estimate.** Rejected: it would be invented data.

## Consequences

- Right after setup, only the provider forecast figure has a meaningful sample. Per-lead-time figures need days of half-hourly ingestion, so they fill in as the scheduler runs. The page shows this honestly instead of hiding it.
- The 30-sample threshold is a judgement call, not a statistical rule. It is a named constant so it is easy to change.
