// Storage account pre bloby: `products` (verejné čítanie blobov — fotky v eshope),
// `invoices` a `reports` (privátne). Shared key prístup je vypnutý — iba Entra ID.

param location string
param tags object
param name string

@description('Principal ID managed identity aplikácií (dostane Storage Blob Data Contributor).')
param blobContributorPrincipalId string

@description('Blob kontajnery a ich verejný prístup.')
param containers array = [
  { name: 'products', publicAccess: 'Blob' }
  { name: 'invoices', publicAccess: 'None' }
  { name: 'reports', publicAccess: 'None' }
]

var storageBlobDataContributorRoleId = 'ba92f5b4-2d11-453d-a403-e96b0029c9fe'

resource storage 'Microsoft.Storage/storageAccounts@2023-05-01' = {
  name: name
  location: location
  tags: tags
  kind: 'StorageV2'
  sku: {
    name: 'Standard_LRS'
  }
  properties: {
    accessTier: 'Hot'
    minimumTlsVersion: 'TLS1_2'
    supportsHttpsTrafficOnly: true
    // Potrebné kvôli kontajneru `products` s verejným čítaním blobov (obrázky produktov).
    allowBlobPublicAccess: true
    allowSharedKeyAccess: false
    defaultToOAuthAuthentication: true
    allowCrossTenantReplication: false
    publicNetworkAccess: 'Enabled'
  }
}

resource blobService 'Microsoft.Storage/storageAccounts/blobServices@2023-05-01' = {
  parent: storage
  name: 'default'
  properties: {
    deleteRetentionPolicy: {
      enabled: true
      days: 7
    }
    containerDeleteRetentionPolicy: {
      enabled: true
      days: 7
    }
  }
}

resource blobContainers 'Microsoft.Storage/storageAccounts/blobServices/containers@2023-05-01' = [
  for c in containers: {
    parent: blobService
    name: c.name
    properties: {
      publicAccess: c.publicAccess
    }
  }
]

resource blobContributor 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(storage.id, blobContributorPrincipalId, storageBlobDataContributorRoleId)
  scope: storage
  properties: {
    principalId: blobContributorPrincipalId
    principalType: 'ServicePrincipal'
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', storageBlobDataContributorRoleId)
  }
}

output id string = storage.id
output name string = storage.name
output blobEndpoint string = storage.properties.primaryEndpoints.blob
