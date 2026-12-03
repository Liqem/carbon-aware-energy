# 0002. How forecast accuracy is measured

Date: 2026-12-03. Status: accepted.

## Context

The [API spike](../api-spike.md) showed that actual values are published for the national (GB) series only. Regional data has forecasts but no actuals. Forecasts are also revised as the period gets closer.

## Decision

Store every fetch as a snapshot with its lead time (minutes between fetch and the period start). Then measure two things:

1. **National accuracy:** forecast at each lead time versus the published `actual`. Reported as mean absolute error (MAE, in gCO2/kWh) and mean absolute percentage error (MAPE).
2. **Regional forecast stability:** the forecast made N hours ahead versus the final near-term forecast (lead time under 30 minutes) for the same period. This is labelled "forecast revision", not "accuracy", because it is not compared with a measured value.

## Alternatives considered

- Report regional "accuracy" against the near-term forecast without relabelling. Rejected: it would overstate what is known.
- Skip regional measurement. Rejected: revision size is still useful to a user deciding whether to trust a far-ahead recommendation.

## Consequences

- The README and the accuracy page state this limit plainly.
- The numbers on the CV will come from the national series, and will say so.
- Accuracy results need data to accumulate. The ingestion job should run for several days before the final README is written.
