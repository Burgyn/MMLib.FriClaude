// Azure Managed Redis (Microsoft.Cache/redisEnterprise). Azure Cache for Redis (Basic/Standard/Premium)
// je na dôchodku a novým zákazníkom už nové cache nevytvorí, preto Managed Redis.
// Zatiaľ ho žiadna služba nepoužíva - je pripravený ako zdroj. Prístupové kľúče sú vypnuté, iba Entra ID.

param location string
param tags object
param name string

@description('SKU. Balanced_B0 je najmenší (0,5 GB).')
param skuName string = 'Balanced_B0'

@description('Vysoká dostupnosť (replika). Pre demo stačí vypnutá - platí sa jeden uzol.')
param highAvailability bool = false

resource cluster 'Microsoft.Cache/redisEnterprise@2025-04-01' = {
  name: name
  location: location
  tags: tags
  sku: {
    name: skuName
  }
  properties: {
    minimumTlsVersion: '1.2'
    highAvailability: highAvailability ? 'Enabled' : 'Disabled'
  }
}

resource database 'Microsoft.Cache/redisEnterprise/databases@2025-04-01' = {
  parent: cluster
  name: 'default'
  properties: {
    clientProtocol: 'Encrypted'
    port: 10000
    clusteringPolicy: 'OSSCluster'
    evictionPolicy: 'VolatileLRU'
    accessKeysAuthentication: 'Disabled'
  }
}

output name string = cluster.name
output hostName string = cluster.properties.hostName
