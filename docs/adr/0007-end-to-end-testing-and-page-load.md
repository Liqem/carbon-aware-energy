# 0007. End-to-end testing, one origin, and measuring page load

Date: 2026-12-03. Status: accepted.

## Context

Unit and integration tests show each part works. They cannot show that the built Angular app, the API and SQL Server work together in a real browser, or how fast the page loads. Milestone 5 adds that, and CI needs it to be repeatable.

## Decisions

1. **The API serves the built Angular app.** One origin means no CORS rules and no second host to deploy. Unknown `/api` paths stay 404, and any other unknown path returns `index.html`, so refreshing on `/planner` works. Tests cover both rules.
2. **Playwright runs against the real stack.** It starts the real API on a real SQL Server and opens a real Chromium. Nothing inside the app is faked.
3. **Only the NESO API is replaced, by a small local stub.** The live API changes every half hour, so a test could not say what number to expect, and a run should not depend on a third party. The stub follows fixed rules written at the top of `e2e/stub/neso-stub.mjs`, for example "the greenest half hour is 12 hours ahead" and "every past forecast is 10 g too high". The app talks to it through a new `Neso:BaseUrl` setting, which defaults to the real API.
4. **Tests anchor on stored data, not the clock.** They read the first stored period from the API and work out "12 hours ahead" from that, so a run that crosses a half-hour boundary still passes.
5. **The database is recreated for every run** with `dotnet ef database drop` and `update`, using a separate `CarbonAwareE2E` database. A schema change is therefore exercised by the migrations, not by hand-made tables.
6. **Accessibility and layout stability are tests, not afterthoughts.** `axe-core` checks each page against WCAG 2.1 A and AA rules. A layout test measures Cumulative Layout Shift with a slowed API and a phone-sized screen, and fails above 0.1.
7. **Lighthouse measures page load and records the median of 3 runs per page.** It uses Lighthouse's default simulated phone on slow 4G, which is deliberately harsh. It runs as a separate command (`npm run perf`) because it is slow and noisy. Results go to the CI job summary. Nothing in the docs is estimated.
8. **Coverage is summarised by our own small tool.** `tools/coverage` reads the Cobertura (.NET) and Clover (Angular) reports and prints line coverage with the counts behind it. On `main`, CI publishes two small JSON files to a `badges` branch, and the README badges read them through shields.io. This needs no third-party account or token.
9. **API tests run in the Production environment**, like the deployed app. In Development ASP.NET remembers whatever `wwwroot` held at build time, which made results depend on the machine.

## Alternatives considered

- **Mock the browser's network calls instead of running an API.** Faster, but it would not catch a mismatch between what the API sends and what the app expects.
- **Run E2E against the live NESO API.** Realistic, but numbers change every half hour, so assertions would be vague, and an outage would fail the build.
- **Codecov or Coveralls for coverage.** They need an account and a token. The small tool is about 60 lines, fully tested, and shows the line counts.
- **Cypress.** A good tool, but Playwright was named in the project brief and has built-in multi-browser support and tracing.

## Consequences

- Playwright downloads a browser (about 300 MB) the first time it runs.
- The E2E job takes about as long as the other two jobs together. It runs in parallel with them.
- Lighthouse numbers on a CI runner and on a laptop differ. The README quotes the CI figures and says so.
- The E2E suite found two real defects (see `docs/testing-strategy.md`), which shows it is worth its cost.
