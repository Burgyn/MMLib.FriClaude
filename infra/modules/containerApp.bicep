// Generický modul pre jednu Container App (jedna Aspire služba = jedna Container App).

param location string
param tags object

@description('Názov Container App, napr. ca-zrnko-catalog-prod.')
param name string

@description('Aspire resource name služby (gateway, catalog, ...). Použije sa v tagoch.')
param serviceName string

param environmentId string
param identityId string
param registryLoginServer string

@description('Celý image reference (registry/repo:tag).')
param image string

@description('True, ak beží placeholder image (prvé nasadenie pred existenciou vlastných image).')
param isPlaceholderImage bool

@allowed(['external', 'internal', 'none'])
param ingress string

@description('Port, na ktorom počúva kontajner (kontrakt: 8080).')
param targetPort int = 8080

@description('Env premenné kontajnera: [{ name, value } | { name, secretRef }].')
param env array = []

@description('Container App secrets: [{ name, value }].')
@secure()
param secrets object

@allowed(['Single', 'Multiple'])
param revisionMode string = 'Single'

@description('Traffic pravidlá ingressu. Prázdne = 100 % na najnovšiu revíziu.')
param traffic array = []

param minReplicas int = 1
param maxReplicas int = 3

@description('Počet súbežných requestov na repliku, pri ktorom KEDA pridá ďalšiu repliku.')
param concurrentRequests int = 50

param cpu string = '0.25'
param memory string = '0.5Gi'

var hasIngress = ingress != 'none'

var defaultTraffic = [
  {
    latestRevision: true
    weight: 100
  }
]

// Health probes podľa ServiceDefaults (/alive = liveness, /health = readiness).
// Placeholder image tieto endpointy nemá, preto sa probes zapnú až s reálnym image.
var probes = isPlaceholderImage
  ? []
  : [
      {
        type: 'Liveness'
        httpGet: {
          path: '/alive'
          port: targetPort
        }
        initialDelaySeconds: 5
        periodSeconds: 10
        failureThreshold: 3
      }
      {
        type: 'Readiness'
        httpGet: {
          path: '/health'
          port: targetPort
        }
        initialDelaySeconds: 5
        periodSeconds: 10
        failureThreshold: 6
      }
      {
        type: 'Startup'
        httpGet: {
          path: '/alive'
          port: targetPort
        }
        initialDelaySeconds: 2
        periodSeconds: 5
        failureThreshold: 24
      }
    ]

@description('''Service Bus subscriptions, ktoré služba číta: [{ topic: string, subscription: string }].
Pri minReplicas 0 ju prebudí správa v subscription (KEDA azure-servicebus, prihlásenie identitou).''')
param serviceBusSubscriptions array = []

@description('Názov Service Bus namespace (bez .servicebus.windows.net), povinný pri serviceBusSubscriptions.')
param serviceBusNamespace string = ''

var serviceBusScaleRules = [
  for sub in serviceBusSubscriptions: {
    name: 'sb-${sub.topic}-${sub.subscription}'
    custom: {
      type: 'azure-servicebus'
      metadata: {
        namespace: serviceBusNamespace
        topicName: sub.topic
        subscriptionName: sub.subscription
        messageCount: '5'
      }
      identity: identityId
    }
  }
]

var httpScaleRules = hasIngress
  ? [
      {
        name: 'http-concurrency'
        http: {
          metadata: {
            concurrentRequests: string(concurrentRequests)
          }
        }
      }
    ]
  : []

resource app 'Microsoft.App/containerApps@2025-01-01' = {
  name: name
  location: location
  tags: union(tags, { 'zrnko-service': serviceName })
  identity: {
    type: 'UserAssigned'
    userAssignedIdentities: {
      '${identityId}': {}
    }
  }
  properties: {
    environmentId: environmentId
    workloadProfileName: 'Consumption'
    configuration: {
      activeRevisionsMode: revisionMode
      maxInactiveRevisions: 20
      registries: [
        {
          server: registryLoginServer
          identity: identityId
        }
      ]
      secrets: secrets.items
      ingress: hasIngress
        ? {
            external: ingress == 'external'
            targetPort: targetPort
            transport: 'auto'
            allowInsecure: false
            traffic: empty(traffic) ? defaultTraffic : traffic
          }
        : null
    }
    template: {
      containers: [
        {
          name: serviceName
          image: image
          env: env
          resources: {
            cpu: json(cpu)
            memory: memory
          }
          probes: probes
        }
      ]
      scale: {
        minReplicas: minReplicas
        maxReplicas: maxReplicas
        rules: concat(httpScaleRules, serviceBusScaleRules)
      }
    }
  }
}

output id string = app.id
output name string = app.name
output fqdn string = hasIngress ? app.properties.configuration.ingress.fqdn : ''
output latestRevisionName string = app.properties.latestRevisionName
