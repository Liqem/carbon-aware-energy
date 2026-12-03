# 0005. Front end approach: standalone Angular, signals, hand-drawn SVG chart

Date: 2026-12-03. Status: accepted.

## Context

The front end has two pages (a forecast dashboard and a planner) and one visual (a bar chart of 97 half-hour values). It must be accessible, fast to load, and simple enough that every line can be explained.

## Decisions

1. **Standalone components, signals and the new control flow (`@if`, `@for`, `@switch`).** This is the current Angular style, so there are no NgModules to explain. State lives in signals, and derived values (current period, greenest period) are `computed`, so they cannot drift out of sync with the data.
2. **One service owns every URL.** `CarbonApiService` is the only code that knows the API paths. Components receive it by injection, so tests replace it with a plain object and the real HTTP layer is tested once, in its own spec.
3. **Errors show the API's own message.** The API returns RFC 9457 `ProblemDetails` whose `detail` is written for people. `problemMessage` shows it, falls back to a generic sentence, and never exposes status codes.
4. **The chart is hand-drawn SVG.** One bar per half hour needs a scale and a loop. A charting library would add bundle size and another API to learn. The maths lives in `chart-geometry.ts`, a pure function with its own tests. The y axis starts at zero on purpose, so small differences are not exaggerated.
5. **Accessibility is built in, not added later.** Colour is never the only signal: bands also appear as text, the chart has a text summary and per-bar tooltips, and a collapsible table holds the exact numbers. Focus outlines are visible, and results are announced through `aria-live`.
6. **Band colours come from the provider's label.** We use the `index` string the API sends instead of our own thresholds, so our colours cannot disagree with the provider's published bands.
7. **Same-origin URLs.** The app calls `/api/...`. In development the Angular dev server proxies to the .NET API, and in production the API serves the built app, so no CORS rules are needed.
8. **Appliance presets are labelled as typical values.** Defaults such as 0.5 kW for a washing machine are approximations the user can overwrite, and the form says so. Real answers depend on the user's appliance.

## Alternatives considered

- **Chart.js or ngx-charts:** quicker for complex charts, but this chart is simple and the dependency would be a large share of the bundle.
- **NgRx:** far more machinery than two pages with local state need.
- **Template-driven or reactive forms:** the planner has five fields and one submit, so plain signals and event handlers are enough.

## Consequences

- Tests run on Vitest with jsdom (the Angular default), with no browser needed in CI. Real-browser behaviour is covered by Playwright in milestone 5.
- Time is shown in the viewer's local time zone through Angular's `date` pipe. This is correct for a UK audience but should be revisited if the app is used elsewhere.
