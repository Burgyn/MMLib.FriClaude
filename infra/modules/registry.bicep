// Azure Container Registry (Basic, admin user vypnutý) + AcrPull pre managed identity aplikácií.
// Každé prostredie má vlastný registry; image sa buildí raz (do test) a do prod sa
// propaguje cez `az acr import` — rovnaký digest, žiadny rebuild.

param location string
param tags object
param name string

@description('Principal ID managed identity, ktorá bude z registry ťahať image.')
param pullPrincipalId string

var acrPullRoleId = '7f951dda-4ed3-4680-a7ca-43fe172d538d'

resource registry 'Microsoft.ContainerRegistry/registries@2023-07-01' = {
  name: name
  location: location
  tags: tags
  sku: {
    name: 'Basic'
  }
  properties: {
    adminUserEnabled: false
    // Private endpoint / network rules sú len v Premium SKU; pre demo stačí verejný endpoint + Entra auth.
    publicNetworkAccess: 'Enabled'
  }
}

resource acrPull 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(registry.id, pullPrincipalId, acrPullRoleId)
  scope: registry
  properties: {
    principalId: pullPrincipalId
    principalType: 'ServicePrincipal'
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', acrPullRoleId)
  }
}

output id string = registry.id
output name string = registry.name
output loginServer string = registry.properties.loginServer
