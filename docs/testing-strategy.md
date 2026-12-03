# Testing strategy

What is tested, where, and why. Numbers are in [metrics.md](metrics.md).

## The layers

| Layer | Tool | What it proves | Speed |
| --- | --- | --- | --- |
| Domain unit tests | xUnit | Pure rules are right: best window, accuracy maths, slot arithmetic | milliseconds |
| Infrastructure tests | xUnit + real SQL Server | Queries, constraints, idempotent ingestion, the background timer | seconds |
| API tests | xUnit + `WebApplicationFactory` + real SQL Server | HTTP behaviour: validation, status codes, JSON shape, hosting of the app | seconds |
| Scheduler function tests | xUnit | The timer function runs ingestion once, lets failures escape so Azure records them, and its start-up wiring resolves | milliseconds |
| Component tests | Vitest + jsdom | Each Angular component and service behaves, with the API replaced by a plain object | seconds |
| End-to-end tests | Playwright + real Chromium | The whole stack works together, including accessibility and layout stability | about 40 seconds |
| Page-load measurement | Lighthouse | How fast the pages load on a slow phone | about 2 minutes |
| Tool tests | `node --test` | The NESO stub and the coverage tool do what they claim | milliseconds |

## Principles

1. **Real dependencies where it is cheap.** SQL Server runs in a container in CI and as Express locally. A fake database would pass tests that production would fail (unique indexes, `datetimeoffset` rounding).
2. **Fake only what we do not control.** The NESO API is replaced by a fake in .NET tests and by a local stub in end-to-end tests. Time is replaced by `FakeTimeProvider`.
3. **Pure functions for logic.** `BestWindowFinder`, `AccuracyCalculator`, `ForecastSlot` and the chart geometry take values and return values, so the tests are plain arithmetic.
4. **Tests first for new behaviour.** Each milestone's tests were written, seen to fail for the right reason, then made to pass.
5. **Mutation checks.** For important tests I deliberately break the code and confirm the test fails. A test that cannot fail proves nothing. Examples: removing the `/api` fallback made `Unknown_api_paths_stay_404...` fail, and changing the stub's actual value made the accuracy E2E fail.
6. **Show the count behind a number.** Coverage and accuracy figures always come with how many lines or samples they rest on.
7. **Missing data is not zero.** Tests assert that empty buckets say "No data yet".

## What is deliberately not tested

- **The live NESO API.** It is checked by hand in `docs/api-spike.md` and by the live ingestion run recorded in the metrics.
- **Every browser.** Only Chromium runs in CI. The app uses standard HTML, CSS and SVG, but Firefox and Safari are not verified.
- **Azure.** Deployment is verified by a smoke test in milestone 6.

## Defects the end-to-end layer found

These were invisible to the unit tests:

1. **Layout shift up to 0.63 on the Accuracy page** (Google rates under 0.1 as good). Sections appeared one by one and pushed each other, and the footer, down the page. Fixed by showing one loading message until both requests return, keeping old figures on screen while refreshing, and keeping the footer below the first screen. Now 0.000 on every page.
2. **White text on the orange "high" band failed the contrast standard** (3.1 to 1, needs 4.5 to 1). Fixed with dark text. Found by axe, then confirmed by Lighthouse's accessibility score of 96.
3. **The scrollable data table could not be reached with a keyboard.** Fixed with a focusable, labelled scroll region.

## How to run everything

```powershell
dotnet test
cd web; npm test -- --no-watch --coverage; npm run build; cd ..
cd e2e; npm ci; npx playwright install chromium
npm run test:stub
npm run e2e      # recreates the CarbonAwareE2E database, copies the built app, runs Playwright
npm run perf     # Lighthouse, writes e2e/perf-results/
cd ..; node --test "tools/coverage/*.test.mjs"
```

`E2E_SQL` overrides the connection string (the default is local SQL Server Express).
