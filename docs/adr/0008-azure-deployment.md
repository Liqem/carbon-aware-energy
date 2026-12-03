# 0008. Azure deployment: free tiers, managed identity, and a 6 hourly scheduler

Date: 2026-12-03. Status: accepted.

## Context

The app must be live on Azure at the lowest possible cost, with nothing secret in the repository, and with ingestion running unattended so the accuracy page fills with real data.

## Decisions

1. **One web app serves both the API and the Angular app** (App Service, free F1 plan, Linux). One origin and one deployment. The free plan allows 60 CPU minutes a day, has no always-on and no SLA, so the first request after idle is slow. That is acceptable for a portfolio demo and is stated in the README.
2. **The scheduler is an Azure Function on the Flex Consumption plan**, a timer trigger that calls the same `IngestionService` the API uses. It does not call the web app over HTTP, so there is no shared secret, and `POST /api/ingest` stays disabled in production (no `Ingestion__ApiKey` is set). The web app is asleep much of the time on the free plan, so it could not be relied on to run a timer itself (ADR 0004).
3. **The database is the Azure SQL Database free offer**, set to `AutoPause`. When the monthly allowance runs out the database pauses until next month and nothing is billed. The alternative setting would bill for overage, and community reports say that choice cannot be reversed, so it is not used.
4. **Ingestion runs every 6 hours, not every 30 minutes.** This was decided by the owner after seeing the arithmetic below.
   - The free offer gives 100,000 vCore seconds a month ([Microsoft](https://learn.microsoft.com/en-us/azure/azure-sql/database/free-tier-faq?view=azuresql)).
   - Compute is billed at a minimum of 0.5 vCore while the database is awake, and it only pauses after 15 idle minutes, a delay that cannot be changed.
   - A run every 30 minutes keeps it awake about half the time. That is roughly 650,000 vCore seconds a month, about 6.5 times the allowance (my estimate from those figures, not a measurement).
   - A run every 6 hours keeps it awake about 4% of the time, roughly 54,000 vCore seconds, inside the allowance with room for visitors (also an estimate).
   - The schedule is an app setting (`IngestionSchedule`), so it can be changed without a redeploy if the database is upgraded.
5. **No passwords or keys anywhere.** Both apps use system-assigned managed identities. SQL accepts Microsoft Entra sign-in only. The storage account has shared-key access switched off, and the function reaches it through role assignments. Deployment from GitHub uses OpenID Connect, so no Azure credential is stored in GitHub.
6. **Least privilege in the database.** The web app is a reader. The function is a reader and writer and cannot change the schema.
7. **Migrations are applied by a person, from a generated idempotent script**, not by the app at start-up. That keeps the apps from needing schema-changing rights. The deploy workflow produces the script as an artifact.
8. **Infrastructure is a Bicep file** (`infra/main.bicep`), so the setup is reviewable and repeatable. CI compiles and lints it on every change. Deleting the resource group removes everything.
9. **Deploys are manual.** The workflow runs only when someone starts it, and ends with a smoke test that checks the health check, 18 regions, and that the Angular app is served.

## Alternatives considered

- **GitHub Actions cron as the scheduler.** Free and simple, but GitHub often runs scheduled jobs late and may skip some, and it pauses after 60 days without repository activity. Using Azure keeps the whole system in one place and shows more of the platform.
- **Azure SQL Basic tier (about 4 pounds a month, to be confirmed on the price page).** Always on, so half-hourly ingestion and an instant demo. Not chosen to keep the cost at zero. It is a one-line change in the Bicep file plus a retention job, because its 2 GB would fill in months at half-hourly rates.
- **Azure Static Web Apps for the front end.** Also free, but it would add a second origin, CORS rules and a second deployment.
- **Linux Consumption or Windows Consumption for Functions.** Linux Consumption does not support .NET 10, and Microsoft recommends Flex Consumption for new apps.
- **Private networking for SQL.** More secure, but not available at zero cost.

## Consequences

- The data is thinner than the original "every half hour" plan: 4 snapshots a day instead of 48. Accuracy by lead time will take weeks to reach 30 samples per bucket, and the page already says "No data yet" and flags small samples.
- The first visit after a quiet period can take a minute while the database wakes. The deploy smoke test and the front end's retry behaviour allow for this.
- "Allow Azure services" on the SQL firewall lets any Azure address reach the database port. Nobody can sign in without a valid Entra identity, but this is weaker than private networking.
- Nothing in this ADR has run in Azure yet. It is validated by CI (Bicep compile and lint) and will be validated by the first smoke test. Real costs will be recorded in `docs/metrics.md` after the first bill.
