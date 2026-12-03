# 0004. API design, recommendation rules and the ingest endpoint

Date: 2026-12-03. Status: accepted.

## Context

The front end needs regions, a forecast and a "best time" answer. A scheduler needs a way to trigger ingestion that works on Azure's free App Service tier, which sleeps when idle and cannot host an always-on background service.

## Decisions

1. **Controllers with attribute validation.** `[ApiController]` turns bad input into a 400 `ProblemDetails` automatically, and XML comments become the Swagger descriptions. Required query values use `[BindRequired]`, because an unbound `[Range]` parameter is never validated and silently becomes 0 (found by a failing test).
2. **The recommendation is a pure function.** `BestWindowFinder` takes a list, a start, a deadline and a duration, and knows nothing about the database or the clock. Rules:
   - The window is the contiguous run of half hours with the lowest average intensity that finishes by the deadline.
   - Duration is rounded up to whole half hours, because the data has no finer resolution.
   - On a tie the earliest window wins, since waiting has a cost.
   - A window that spans a missing period is never recommended, so the answer only rests on known data.
   - "Run now" means the first complete window, starting from the current half hour. The saving is measured against it and is never negative.
3. **Always the newest forecast.** Reads use every row from the latest fetch slot for the region. Mixing slots would blend old and new forecasts.
4. **Ingestion is an HTTP endpoint protected by an API key.** `POST /api/ingest` with an `X-Api-Key` header lets any scheduler (a GitHub Actions cron, an Azure Function timer, a local script) trigger it. The key comes from configuration, is compared in constant time, and if it is not configured the endpoint returns 503. It fails closed.
5. **Energy figures are optional.** If the caller supplies `powerKw`, the response adds energy (kWh) and grams of CO2 saved. Without it only intensity figures are returned, because guessing an appliance's power would be inventing a number.

## Alternatives considered

- **Minimal APIs:** less ceremony, but controllers keep route, validation and docs together in a form most .NET teams recognise.
- **A hosted background service for ingestion:** simplest locally, but the free App Service tier unloads idle apps, so the job would silently stop.
- **Authenticating ingestion with Azure AD:** stronger, but more setup than this project warrants. The endpoint only triggers a fetch of public data, and the key limits who can cause load.

## Consequences

- Scheduling stays a deployment decision (milestone 6).
- Swagger is public and lists the ingest endpoint, which is acceptable because it is protected by the key.
