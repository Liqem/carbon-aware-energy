// Carbon-Aware Energy: everything that runs in Azure, in one file, so it can be reviewed and repeated.
// Deploy into an empty resource group (see docs/deployment.md). Deleting that resource group removes
// everything here and stops all cost.
//
// There are no passwords or keys in this file or in the app settings it creates:
//   - the apps reach SQL and storage through their managed identities
//   - the storage account has shared-key access switched off

targetScope = 'resourceGroup'

@description('Short lowercase name used to build resource names, for example "carbonaware".')
@minLength(3)
@maxLength(14)
param baseName string = 'carbonaware'

@description('Azure region. It must be allowed by your subscription and support serverless SQL (the free offer needs it).')
param location string = resourceGroup().location

@description('Display name of the person who administers the SQL server (your Microsoft Entra sign-in, for example you@example.com).')
param sqlAdminLogin string

@description('Object ID of that person in Microsoft Entra ID. Find it with: az ad signed-in-user show --query id -o tsv')
param sqlAdminObjectId string

@description('Linux runtime for the web app. Check what the region offers with: az webapp list-runtimes --os linux')
param webRuntime string = 'DOTNETCORE|10.0'

@description('When ingestion runs, as an NCRONTAB expression (seconds first). Default: every 6 hours, which fits the free SQL allowance (ADR 0008).')
param ingestionSchedule string = '0 0 */6 * * *'

var suffix = uniqueString(resourceGroup().id)
var sqlServerName = '${baseName}-sql-${suffix}'
var databaseName = 'CarbonAware'
var webAppName = '${baseName}-web-${suffix}'
var functionAppName = '${baseName}-func-${suffix}'
// Storage account names allow only lowercase letters and digits, 3 to 24 characters.
var storageName = toLower(take('${replace(baseName, '-', '')}st${suffix}', 24))
var deploymentContainer = 'app-package'

// Built-in role IDs. Documented at learn.microsoft.com/azure/role-based-access-control/built-in-roles
var storageBlobDataOwner = 'b7e6dc6d-f1e8-4753-8033-0f276bb0955b'
var storageQueueDataContributor = '974c5e8b-45b9-4653-ba55-5f855dd0fb88'
var storageTableDataContributor = '0a9a7e1f-b9d0-4cc4-a60d-0319b160aaa3'

// ---------- Database ----------

resource sqlServer 'Microsoft.Sql/servers@2024-05-01-preview' = {
  name: sqlServerName
  location: location
  properties: {
    minimalTlsVersion: '1.2'
    publicNetworkAccess: 'Enabled'
    // Sign-in with Microsoft Entra only. SQL logins (and so SQL passwords) are switched off.
    administrators: {
      administratorType: 'ActiveDirectory'
      principalType: 'User'
      login: sqlAdminLogin
      sid: sqlAdminObjectId
      tenantId: subscription().tenantId
      azureADOnlyAuthentication: true
    }
  }
}

// "Allow Azure services": the apps connect from Azure addresses we do not control. Anyone can still
// reach the port from inside Azure, but nobody can sign in without a valid Entra identity. The free
// tier has no private networking, so this is the trade-off (see ADR 0008).
resource allowAzureServices 'Microsoft.Sql/servers/firewallRules@2024-05-01-preview' = {
  parent: sqlServer
  name: 'AllowAzureServices'
  properties: {
    startIpAddress: '0.0.0.0'
    endIpAddress: '0.0.0.0'
  }
}

// The Azure SQL Database free offer: 100,000 vCore seconds and 32 GB a month at no charge.
// AutoPause means that when the allowance runs out the database pauses until next month instead of
// billing. Nothing here can create a charge by running out of allowance.
resource database 'Microsoft.Sql/servers/databases@2024-05-01-preview' = {
  parent: sqlServer
  name: databaseName
  location: location
  sku: {
    name: 'GP_S_Gen5'
    tier: 'GeneralPurpose'
    family: 'Gen5'
    capacity: 1
  }
  properties: {
    useFreeLimit: true
    freeLimitExhaustionBehavior: 'AutoPause'
    minCapacity: json('0.5')
    maxSizeBytes: 34359738368
    requestedBackupStorageRedundancy: 'Local'
  }
}

// ---------- Web app (API and Angular app, one origin) ----------

// F1 is the free plan: 60 CPU minutes a day, no always-on, no SLA. Fine for a portfolio demo.
resource webPlan 'Microsoft.Web/serverfarms@2024-04-01' = {
  name: '${baseName}-plan-${suffix}'
  location: location
  kind: 'linux'
  sku: {
    name: 'F1'
    tier: 'Free'
  }
  properties: {
    reserved: true
  }
}

resource webApp 'Microsoft.Web/sites@2024-04-01' = {
  name: webAppName
  location: location
  kind: 'app,linux'
  identity: {
    type: 'SystemAssigned'
  }
  properties: {
    serverFarmId: webPlan.id
    httpsOnly: true
    siteConfig: {
      linuxFxVersion: webRuntime
      alwaysOn: false // not available on the free plan
      minTlsVersion: '1.2'
      ftpsState: 'Disabled'
      healthCheckPath: '/health'
      appSettings: [
        {
          name: 'ConnectionStrings__Sql'
          // "Active Directory Default" uses the app's managed identity when running in Azure.
          value: 'Server=tcp:${sqlServer.properties.fullyQualifiedDomainName},1433;Database=${databaseName};Authentication=Active Directory Default;Encrypt=True'
        }
        // Ingestion__ApiKey is deliberately not set, so POST /api/ingest stays disabled. The scheduled
        // function ingests directly and the web app never needs to write.
      ]
    }
  }
}

// ---------- Scheduler (Azure Functions, Flex Consumption) ----------

resource storage 'Microsoft.Storage/storageAccounts@2023-05-01' = {
  name: storageName
  location: location
  kind: 'StorageV2'
  sku: {
    name: 'Standard_LRS'
  }
  properties: {
    allowBlobPublicAccess: false
    allowSharedKeyAccess: false // identity-only access, so there are no storage keys to leak
    minimumTlsVersion: 'TLS1_2'
    supportsHttpsTrafficOnly: true
  }
}

resource blobService 'Microsoft.Storage/storageAccounts/blobServices@2023-05-01' = {
  parent: storage
  name: 'default'
}

resource packageContainer 'Microsoft.Storage/storageAccounts/blobServices/containers@2023-05-01' = {
  parent: blobService
  name: deploymentContainer
}

resource functionPlan 'Microsoft.Web/serverfarms@2024-04-01' = {
  name: '${baseName}-funcplan-${suffix}'
  location: location
  kind: 'functionapp'
  sku: {
    name: 'FC1'
    tier: 'FlexConsumption'
  }
  properties: {
    reserved: true
  }
}

resource functionApp 'Microsoft.Web/sites@2024-04-01' = {
  name: functionAppName
  location: location
  kind: 'functionapp,linux'
  identity: {
    type: 'SystemAssigned'
  }
  properties: {
    serverFarmId: functionPlan.id
    httpsOnly: true
    functionAppConfig: {
      deployment: {
        storage: {
          type: 'blobContainer'
          value: '${storage.properties.primaryEndpoints.blob}${deploymentContainer}'
          authentication: {
            type: 'SystemAssignedIdentity'
          }
        }
      }
      scaleAndConcurrency: {
        maximumInstanceCount: 40 // a ceiling, not a target. One run every 6 hours uses one instance.
        instanceMemoryMB: 2048
      }
      runtime: {
        name: 'dotnet-isolated'
        version: '10.0'
      }
    }
    siteConfig: {
      minTlsVersion: '1.2'
      appSettings: [
        {
          name: 'AzureWebJobsStorage__accountName'
          value: storage.name
        }
        {
          name: 'ConnectionStrings__Sql'
          value: 'Server=tcp:${sqlServer.properties.fullyQualifiedDomainName},1433;Database=${databaseName};Authentication=Active Directory Default;Encrypt=True'
        }
        {
          name: 'IngestionSchedule'
          value: ingestionSchedule
        }
      ]
    }
  }
  dependsOn: [
    packageContainer
  ]
}

// The function's identity needs these to hold the timer's lease and to read its deployment package.
resource blobOwnerRole 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  scope: storage
  name: guid(storage.id, functionApp.id, storageBlobDataOwner)
  properties: {
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', storageBlobDataOwner)
    principalId: functionApp.identity.principalId
    principalType: 'ServicePrincipal'
  }
}

resource queueRole 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  scope: storage
  name: guid(storage.id, functionApp.id, storageQueueDataContributor)
  properties: {
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', storageQueueDataContributor)
    principalId: functionApp.identity.principalId
    principalType: 'ServicePrincipal'
  }
}

resource tableRole 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  scope: storage
  name: guid(storage.id, functionApp.id, storageTableDataContributor)
  properties: {
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', storageTableDataContributor)
    principalId: functionApp.identity.principalId
    principalType: 'ServicePrincipal'
  }
}

// ---------- Outputs ----------

output webAppName string = webApp.name
output webAppUrl string = 'https://${webApp.properties.defaultHostName}'
output functionAppName string = functionApp.name
output sqlServerName string = sqlServer.name
output sqlServerFqdn string = sqlServer.properties.fullyQualifiedDomainName
output databaseName string = databaseName
