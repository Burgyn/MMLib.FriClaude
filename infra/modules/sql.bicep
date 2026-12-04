// Azure SQL logical server s Entra-only autentifikáciou a databázy pre jednotlivé služby
// (database-per-service). Entra admin = user-assigned managed identity aplikácií, takže
// služby sa pripájajú cez `Authentication=Active Directory Managed Identity` a netreba
// žiadne T-SQL granty ani SQL heslá.

param location string
param tags object
param serverName string

@description('Názov (login) managed identity, ktorá bude Entra adminom servera.')
param adminIdentityName string

@description('Client ID managed identity. Pre aplikácie/managed identity je SID = client (application) ID.')
param adminIdentityClientId string

@description('Databázy, ktoré sa majú vytvoriť.')
param databaseNames array

@description('SKU databáz. Default Basic (5 DTU, 2 GB) — viď docs/deploy.md prečo nie serverless.')
param databaseSku object = {
  name: 'Basic'
  tier: 'Basic'
  capacity: 5
}

@description('Max veľkosť databázy v bajtoch (Basic max 2 GB). Pri free tier sa nepoužije.')
param maxSizeBytes int = 2147483648

@description('''Free tier (General Purpose serverless, 100 000 vCore-s mesačne na databázu, max 10 na
subscription). Po 15 minútach nečinnosti sa uspí a po minutí limitu sa do konca mesiaca vypne
(AutoPause, nič sa nedoplatí). Dá sa zapnúť len pri vytvorení databázy, existujúcu neprevedie.''')
param useFreeLimit bool = false

var freeSku = {
  name: 'GP_S_Gen5_1'
  tier: 'GeneralPurpose'
  family: 'Gen5'
  capacity: 1
}

var freeProperties = {
  useFreeLimit: true
  freeLimitExhaustionBehavior: 'AutoPause'
  minCapacity: json('0.5')
}

resource sqlServer 'Microsoft.Sql/servers@2023-08-01' = {
  name: serverName
  location: location
  tags: tags
  properties: {
    minimalTlsVersion: '1.2'
    publicNetworkAccess: 'Enabled'
    administrators: {
      administratorType: 'ActiveDirectory'
      azureADOnlyAuthentication: true
      principalType: 'Application'
      login: adminIdentityName
      sid: adminIdentityClientId
      tenantId: tenant().tenantId
    }
  }
}

// Container Apps na consumption pláne nemajú stabilnú odchádzajúcu IP, preto povoľujeme
// prístup z Azure služieb (0.0.0.0). Produkčná alternatíva: VNet-integrated environment
// + private endpoint pre SQL (drahšie, mimo rozsahu dema).
resource allowAzureServices 'Microsoft.Sql/servers/firewallRules@2023-08-01' = {
  parent: sqlServer
  name: 'AllowAllWindowsAzureIps'
  properties: {
    startIpAddress: '0.0.0.0'
    endIpAddress: '0.0.0.0'
  }
}

resource databases 'Microsoft.Sql/servers/databases@2023-08-01' = [
  for db in databaseNames: {
    parent: sqlServer
    name: db
    location: location
    tags: union(tags, { 'zrnko-database': db })
    sku: useFreeLimit ? freeSku : databaseSku
    properties: union(
      {
        collation: 'SQL_Latin1_General_CP1_CI_AS'
        requestedBackupStorageRedundancy: 'Local'
        zoneRedundant: false
      },
      // Free databáza povolí len predvolenú max veľkosť (32 GB), vlastnú hodnotu odmietne.
      useFreeLimit ? freeProperties : { maxSizeBytes: maxSizeBytes }
    )
  }
]

output id string = sqlServer.id
output name string = sqlServer.name
output fullyQualifiedDomainName string = sqlServer.properties.fullyQualifiedDomainName
