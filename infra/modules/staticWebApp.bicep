// Azure Static Web App pre Angular storefront. Obsah sa nasadzuje z pipeline
// (deployment token), nie cez GitHub integráciu SWA — build robí náš workflow.

@description('SWA je dostupná len v niektorých regiónoch (westeurope, centralus, eastus2, westus2, eastasia).')
param location string
param tags object
param name string

@allowed(['Free', 'Standard'])
param sku string = 'Free'

resource staticWebApp 'Microsoft.Web/staticSites@2023-12-01' = {
  name: name
  location: location
  tags: tags
  sku: {
    name: sku
    tier: sku
  }
  properties: {
    // Nasadzujeme cez deployment token z GitHub Actions, nie cez SWA-managed workflow.
    provider: 'None'
    allowConfigFileUpdates: true
    stagingEnvironmentPolicy: 'Enabled'
  }
}

output id string = staticWebApp.id
output name string = staticWebApp.name
output defaultHostname string = staticWebApp.properties.defaultHostname
