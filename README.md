# Carbon-Aware Energy

A web app that shows when electricity in each Great Britain region is greenest, recommends the best time to run appliances or charge an electric car, and measures how accurate the carbon forecasts were.

> Work in progress. The full README (live demo, screenshots, architecture diagram, results table) is written in the final milestone.

## Planned stack

C# .NET API, Angular (TypeScript), SQL Server, Playwright end-to-end tests, GitHub Actions, Azure.

## Data source

[NESO Carbon Intensity API](https://carbonintensity.org.uk) (free, no sign-up). See [docs/api-spike.md](docs/api-spike.md) for what was verified against the live API.

## Running the tests (so far)

You need the .NET 10 SDK and a local SQL Server (the tests create and delete their own throwaway databases). By default they connect to `localhost\SQLEXPRESS` with Windows authentication. To use another server, set `CARBONAWARE_TEST_SQL` to a connection string without a database name.

```powershell
dotnet test
```

## Documentation

- [Architecture decision records](docs/adr)
- [Project metrics](docs/metrics.md)

## Licence

[MIT](LICENSE)
