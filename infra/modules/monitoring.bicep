// Log Analytics workspace + workspace-based Application Insights.
// Container Apps environment posiela konzolové logy do workspace, služby posielajú
// OpenTelemetry (traces, metrics, logs) do Application Insights cez connection string.

@description('Azure región.')
param location string

@description('Tagy pre všetky zdroje.')
param tags object

@description('Názov Log Analytics workspace.')
param logAnalyticsName string

@description('Názov Application Insights.')
param appInsightsName string

@description('Retencia logov v dňoch.')
@minValue(30)
@maxValue(730)
param retentionInDays int = 30

@description('Denný strop ingestu v GB (ochrana rozpočtu demo prostredia). -1 = bez limitu.')
param dailyQuotaGb int = 1

resource logAnalytics 'Microsoft.OperationalInsights/workspaces@2023-09-01' = {
  name: logAnalyticsName
  location: location
  tags: tags
  properties: {
    sku: {
      name: 'PerGB2018'
    }
    retentionInDays: retentionInDays
    workspaceCapping: {
      dailyQuotaGb: dailyQuotaGb
    }
    features: {
      enableLogAccessUsingOnlyResourcePermissions: true
    }
  }
}

resource appInsights 'Microsoft.Insights/components@2020-02-02' = {
  name: appInsightsName
  location: location
  tags: tags
  kind: 'web'
  properties: {
    Application_Type: 'web'
    WorkspaceResourceId: logAnalytics.id
    IngestionMode: 'LogAnalytics'
    RetentionInDays: retentionInDays
  }
}

output logAnalyticsId string = logAnalytics.id
output logAnalyticsName string = logAnalytics.name
output appInsightsId string = appInsights.id
output appInsightsName string = appInsights.name
