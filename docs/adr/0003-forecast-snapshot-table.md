# 0003. Store every forecast as an immutable snapshot

Date: 2026-12-03. Status: accepted.

## Context

The accuracy page needs to answer "what did we think the intensity would be N hours ahead, and what happened?". The API only ever shows its latest forecast for a period, so history exists only if we keep it ourselves.

## Decision

- `ForecastSnapshot` rows are append-only: one row per region, forecast period and fetch slot.
- The fetch time is rounded down to a half-hour **slot**. A unique index on (slot, region, period) makes ingestion idempotent, so a retry or a double run cannot create duplicates.
- Each row stores `LeadMinutes` (period start minus slot) so accuracy queries can group by lead time without recalculating.
- `NationalActual` is the exception. It is updated in place, because the actual value is published after the period ends and the same period is first stored without it.
- All timestamps are `DateTimeOffset` in UTC, stored as `datetimeoffset(0)`. EF Core returns `DateTime` columns with an unspecified kind, which is an easy way to introduce hour-long bugs around daylight saving. `DateTimeOffset` carries its offset with it.

## Storage size

One fetch is 18 regions by 97 periods, 1,746 rows. Two fetches an hour is about 84,000 rows a day, so around 30 million a year. These row counts are arithmetic, not measured sizes. Whether that fits the Azure SQL free tier storage limit for the months this project needs must be checked once data accumulates, and a retention rule (for example, drop snapshots older than 90 days) is listed as future work.

## Alternatives considered

- **Overwrite the latest forecast per period:** smallest table, but destroys the history the accuracy page depends on.
- **Store only the 24 hours ahead forecast:** smaller, but removes the ability to chart error against lead time.

## Consequences

- Writes are cheap and safe to repeat.
- Reads for accuracy use the (region, period) index.
- A live smoke test found that the API's first period can start before the requested `from`. Existing rows are therefore looked up by the periods returned, not by the requested window (regression test: `Run_Twice_WhenApiReturnsAPeriodBeforeTheRequestedWindow_DoesNotDuplicate`).
