// Plánovaný Container Apps Job (cron). Zrnko.Jobs image beží v režime podľa argumentov.

param location string
param tags object

@description('Názov jobu, napr. caj-zrnko-traffic-prod.')
param name string

@description('Režim Zrnko.Jobs (traffic | daily-report). Použije sa v tagoch a ako názov kontajnera.')
param jobName string

param environmentId string
param identityId string
param registryLoginServer string
param image string

@description('True, ak beží placeholder image — vtedy sa neposielajú argumenty Zrnko.Jobs.')
param isPlaceholderImage bool

@description('Cron výraz (UTC). Prázdny = job sa spúšťa len ručne (az containerapp job start).')
param cronExpression string

@description('Argumenty kontajnera, napr. ["traffic", "--duration", "60"].')
param args array

param env array = []

@description('Max dĺžka behu jednej repliky v sekundách.')
param replicaTimeout int = 300

param cpu string = '0.25'
param memory string = '0.5Gi'

resource job 'Microsoft.App/jobs@2024-03-01' = {
  name: name
  location: location
  tags: union(tags, { 'zrnko-job': jobName })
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
      triggerType: empty(cronExpression) ? 'Manual' : 'Schedule'
      replicaTimeout: replicaTimeout
      replicaRetryLimit: 1
      scheduleTriggerConfig: empty(cronExpression)
        ? null
        : {
            cronExpression: cronExpression
            parallelism: 1
            replicaCompletionCount: 1
          }
      manualTriggerConfig: empty(cronExpression)
        ? {
            parallelism: 1
            replicaCompletionCount: 1
          }
        : null
      registries: [
        {
          server: registryLoginServer
          identity: identityId
        }
      ]
    }
    template: {
      containers: [
        {
          name: jobName
          image: image
          args: isPlaceholderImage ? [] : args
          env: env
          resources: {
            cpu: json(cpu)
            memory: memory
          }
        }
      ]
    }
  }
}

output id string = job.id
output name string = job.name
