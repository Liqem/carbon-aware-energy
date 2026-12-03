# Deployment to Azure

How to put the app on Azure, what it costs, and how to remove it. The reasoning is in [ADR 0008](adr/0008-azure-deployment.md).

> **Status: not run successfully end to end.** A first attempt on an Azure for Students subscription was stopped (region limits, and the free SQL offer was refused). Read the outcome section of the ADR before starting. Expect the function plan declaration in infra/main.bicep to need debugging, and check that your region supports the free SQL offer, or use the Basic tier.

## What gets created

| Resource | Tier | Cost | Note |
| --- | --- | --- | --- |
| Resource group | n/a | 0 | Everything lives in one, so one command removes it all |
| App Service plan and web app | F1 (free) | 0 | 60 CPU minutes a day, no always-on, no SLA |
| SQL server and database | Free offer, AutoPause | 0 | 100,000 vCore seconds and 32 GB a month. At the limit it pauses, it never bills |
| Function app and plan | Flex Consumption | pence at most | A run every 6 hours is far inside the free grant. Check the first bill |
| Storage account | Standard LRS | pence at most | Holds the function's package and timer state |

The only recurring cost expected is the storage account, and I have not measured it yet. Record the real first month's bill in [metrics.md](metrics.md).

## Before you start

- An Azure subscription (azure.com/free) and the Azure CLI. Sign in with `az login`.
- The GitHub CLI signed in (`gh auth login`).
- Set a budget alert first, so any surprise reaches you by email: Azure portal, Cost Management, Budgets, for example 5 pounds a month.

## 1. Create the resources

```powershell
az login
az account set --subscription "<your subscription name or id>"
# Pick a region your subscription allows. List any restriction with: az policy assignment list
az group create --name rg-carbon-aware --location <region>
$me = az ad signed-in-user show --query "{id:id, name:userPrincipalName}" -o json | ConvertFrom-Json
```

Look before you create. `what-if` lists what would be made and changes nothing:

```powershell
az deployment group what-if --resource-group rg-carbon-aware --template-file infra/main.bicep --parameters sqlAdminLogin=$($me.name) sqlAdminObjectId=$($me.id) location=<region>
```

Then create them:

```powershell
az deployment group create --resource-group rg-carbon-aware --template-file infra/main.bicep --parameters sqlAdminLogin=$($me.name) sqlAdminObjectId=$($me.id) --query properties.outputs
```

If the web runtime is rejected, list what the region offers with `az webapp list-runtimes --os linux` and pass `webRuntime=...`.

## 2. Create the database tables and give the apps access

1. Open the database in the Azure portal, then Query editor, and sign in with your Entra account. If it says your IP is blocked, use the "Add your IP" link, which adds a firewall rule for you.
2. Paste and run `migrate.sql`. Generate it with:

```powershell
dotnet tool restore
dotnet ef migrations script --idempotent --project src/CarbonAware.Infrastructure --output migrate.sql
```

3. Paste and run [infra/grant-sql-access.sql](../infra/grant-sql-access.sql), after replacing the two names with the deployment's `webAppName` and `functionAppName` outputs.

## 3. Let GitHub deploy without a password

This creates an identity that GitHub Actions can use, trusted only for this repository's `production` environment, with rights only on this resource group.

```powershell
$appId = az ad app create --display-name "carbon-aware-github-deploy" --query appId -o tsv
az ad sp create --id $appId
$sub = az account show --query id -o tsv
az role assignment create --assignee $appId --role Contributor --scope "/subscriptions/$sub/resourceGroups/rg-carbon-aware"
$cred = '{"name":"github-production","issuer":"https://token.actions.githubusercontent.com","subject":"repo:Liqem/carbon-aware-energy:environment:production","audiences":["api://AzureADTokenExchange"]}'
$cred | Set-Content cred.json
az ad app federated-credential create --id $appId --parameters cred.json
Remove-Item cred.json
```

Then store the identifiers (they are not secrets) as repository variables:

```powershell
gh variable set AZURE_CLIENT_ID --body $appId
gh variable set AZURE_TENANT_ID --body (az account show --query tenantId -o tsv)
gh variable set AZURE_SUBSCRIPTION_ID --body $sub
gh variable set AZURE_RESOURCE_GROUP --body rg-carbon-aware
gh variable set AZURE_WEBAPP_NAME --body "<webAppName output>"
gh variable set AZURE_FUNCTIONAPP_NAME --body "<functionAppName output>"
```

## 4. Deploy

In GitHub, Actions, Deploy, Run workflow. It builds, deploys both apps, and ends with a smoke test. Open the `webAppUrl` output to see the site. The first load can take a minute while the free database wakes.

## Checking on it

- **Is the scheduler running?** Function app, Functions, IngestForecasts, Monitor. There should be a run every 6 hours.
- **How much free allowance is left?** Database, Overview, "Free amount remaining". Setting an alert on that metric for under 10,000 vCore seconds is sensible.
- **What is it costing?** Cost Management. Record the figure in `docs/metrics.md`.

## Moving to half-hourly ingestion later

Change the database SKU in `infra/main.bicep` to Basic (remove the free-offer settings), set `ingestionSchedule` to `0 */30 * * * *`, and add a retention job to stop the 2 GB filling. Redeploy.

## Removing everything

```powershell
az group delete --name rg-carbon-aware --yes
```

This deletes every resource above and stops all cost. The identity created in step 3 can be removed with `az ad app delete --id $appId`.
