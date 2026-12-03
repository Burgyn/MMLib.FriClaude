// Service Bus namespace (Standard — Basic nepodporuje topics) s topicmi a subscriptions
// podľa kontraktu. Lokálna (SAS) autentifikácia je vypnutá, prístup len cez Entra ID.

param location string
param tags object
param name string

@description('Principal ID managed identity aplikácií (dostane Azure Service Bus Data Owner).')
param dataOwnerPrincipalId string

@description('Topics a ich subscriptions: [{ name: string, subscriptions: string[] }].')
param topics array = [
  {
    name: 'orders'
    subscriptions: ['loyalty', 'invoicing', 'notifications']
  }
  {
    name: 'invoices'
    subscriptions: ['notifications']
  }
]

var serviceBusDataOwnerRoleId = '090c5cfd-751d-490a-894a-3ce6f1109419'

var subscriptionList = flatten(map(range(0, length(topics)), i => map(topics[i].subscriptions, s => { topicIndex: i, name: s })))

resource namespace 'Microsoft.ServiceBus/namespaces@2024-01-01' = {
  name: name
  location: location
  tags: tags
  sku: {
    name: 'Standard'
    tier: 'Standard'
  }
  properties: {
    minimumTlsVersion: '1.2'
    disableLocalAuth: true
    publicNetworkAccess: 'Enabled'
  }
}

resource topicResources 'Microsoft.ServiceBus/namespaces/topics@2024-01-01' = [
  for topic in topics: {
    parent: namespace
    name: topic.name
    properties: {
      defaultMessageTimeToLive: 'P14D'
      maxSizeInMegabytes: 1024
      enableBatchedOperations: true
      supportOrdering: false
    }
  }
]

resource subscriptions 'Microsoft.ServiceBus/namespaces/topics/subscriptions@2024-01-01' = [
  for sub in subscriptionList: {
    parent: topicResources[sub.topicIndex]
    name: sub.name
    properties: {
      maxDeliveryCount: 10
      lockDuration: 'PT1M'
      deadLetteringOnMessageExpiration: true
      deadLetteringOnFilterEvaluationExceptions: true
      enableBatchedOperations: true
    }
  }
]

resource dataOwner 'Microsoft.Authorization/roleAssignments@2022-04-01' = {
  name: guid(namespace.id, dataOwnerPrincipalId, serviceBusDataOwnerRoleId)
  scope: namespace
  properties: {
    principalId: dataOwnerPrincipalId
    principalType: 'ServicePrincipal'
    roleDefinitionId: subscriptionResourceId('Microsoft.Authorization/roleDefinitions', serviceBusDataOwnerRoleId)
  }
}

output id string = namespace.id
output name string = namespace.name
// Kontrakt: ConnectionStrings__messaging = fully qualified namespace (Aspire klient + AZURE_CLIENT_ID).
output fullyQualifiedNamespace string = '${namespace.name}.servicebus.windows.net'
