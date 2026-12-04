// =============================================================================
// Zrnko — Azure infraštruktúra jedného prostredia (test | prod)
//
//   az deployment group create -g rg-zrnko-<env> -f infra/main.bicep -p infra/main.<env>.bicepparam
//
// Konvencia názvov: <typ>-zrnko-<služba?>-<env>[-<suffix>] podľa Cloud Adoption Framework
// skratiek (ca = Container App, caj = Container Apps Job, cae = environment, ...).
// Globálne unikátne názvy (ACR, SQL, Service Bus, Storage) majú krátky deterministický suffix.
// =============================================================================

targetScope = 'resourceGroup'

@description('Prostredie.')
@allowed(['test', 'prod'])
param environmentName string

@description('Azure región pre všetky zdroje okrem Static Web App.')
param location string = resourceGroup().location

@description('Región pre Static Web App (podporované: westeurope, centralus, eastus2, westus2, eastasia).')
param staticWebAppLocation string = 'westeurope'

@description('Región pre Azure SQL. West Europe niekedy neprijíma nové SQL servery (RegionDoesNotAllowProvisioning).')
param sqlLocation string = location

@allowed(['Free', 'Standard'])
param staticWebAppSku string = 'Free'

@description('''Aktuálny stav už nasadených aplikácií (image + traffic), aby infra deploy neprepísal
image nasadené pipeline-om a neprepol traffic v prod. Plní ho scripts/get-app-state.sh.
Tvar: { "<služba>": { "image": "...", "traffic": [ ... ] } }. Prázdny objekt = prvé nasadenie.''')
param existingApps object = {}

@description('Placeholder image pre HTTP služby pred prvým buildom (verejný, počúva na 8080 ako naše služby).')
param placeholderImage string = 'mcr.microsoft.com/dotnet/samples:aspnetapp'

@description('Placeholder image pre Container Apps Jobs pred prvým buildom (skončí sám).')
param placeholderJobImage string = 'mcr.microsoft.com/k8se/quickstart-jobs:latest'

@description('Minimálny počet replík pre každú službu.')
param minReplicas object

@description('''Cron jobu traffic (simulácia nákupov, UTC). Prázdny = len ručné spustenie, aby job
neprebúdzal aplikácie a databázy, keď sa demo neukazuje.''')
param trafficCron string = ''

@description('Maximálny počet replík pre HTTP služby.')
param maxReplicas int = 3

@description('Prod: HTTP služby v Multiple revision mode (staging revízia + swap).')
param multipleRevisions bool = false

@description('SKU SQL databáz.')
param sqlDatabaseSku object = {
  name: 'Basic'
  tier: 'Basic'
  capacity: 5
}

@description('Databázy vo free tieri Azure SQL namiesto sqlDatabaseSku (viď modules/sql.bicep).')
param sqlUseFreeLimit bool = false

@description('Denný strop ingestu logov (GB).')
param logDailyQuotaGb int = 1

@description('Kľúč pre chaos endpoint warehouse služby. Prázdne = deterministicky vygenerovaný z RG.')
@secure()
param chaosKey string = ''

@description('Doplnkové tagy.')
param extraTags object = {}

// -----------------------------------------------------------------------------
// Názvy a konštanty
// -----------------------------------------------------------------------------

var suffix = take(uniqueString(subscription().id, resourceGroup().id), 5)
// SQL server má vlastný suffix aj podľa regiónu: ARM si pamätá názov servera, ktorého vytvorenie zlyhalo,
// a rovnaký názov v inom regióne odmietne (InvalidResourceLocation).
var sqlSuffix = take(uniqueString(subscription().id, resourceGroup().id, sqlLocation), 5)

var tags = union(
  {
    application: 'zrnko'
    environment: environmentName
    'managed-by': 'bicep'
    purpose: 'fri-uniza-demo'
  },
  extraTags
)

var names = {
  logAnalytics: 'log-zrnko-${environmentName}'
  appInsights: 'appi-zrnko-${environmentName}'
  identity: 'id-zrnko-${environmentName}'
  registry: 'crzrnko${environmentName}${suffix}'
  sqlServer: 'sql-zrnko-${environmentName}-${sqlSuffix}'
  serviceBus: 'sbns-zrnko-${environmentName}-${suffix}'
  storage: 'stzrnko${environmentName}${suffix}'
  redis: 'redis-zrnko-${environmentName}-${suffix}'
  dashboard: 'dash-zrnko-${environmentName}'
  containerAppsEnvironment: 'cae-zrnko-${environmentName}'
  staticWebApp: 'stapp-zrnko-${environmentName}'
}

func containerAppName(service string, env string) string => 'ca-zrnko-${service}-${env}'

// Služby podľa docs/demo-contract.md. `dependsOn` = služby, ktoré volá cez HTTP (service discovery).
var services = [
  {
    name: 'gateway'
    ingress: 'external'
    database: ''
    // Service Bus subscriptions, ktoré služba číta (prebudia ju pri minReplicas 0).
    subscriptions: []
    messaging: false
    blobs: false
    dependsOn: ['catalog', 'orders', 'warehouse', 'loyalty', 'invoicing']
  }
  {
    name: 'catalog'
    ingress: 'internal'
    database: 'catalogdb'
    subscriptions: []
    messaging: false
    blobs: true
    dependsOn: ['warehouse']
  }
  {
    name: 'orders'
    ingress: 'internal'
    database: 'ordersdb'
    subscriptions: []
    messaging: true
    blobs: false
    dependsOn: ['catalog', 'warehouse', 'invoicing']
  }
  {
    name: 'warehouse'
    ingress: 'internal'
    database: 'warehousedb'
    subscriptions: []
    messaging: false
    blobs: false
    dependsOn: []
  }
  {
    name: 'loyalty'
    ingress: 'internal'
    database: 'loyaltydb'
    subscriptions: [{ topic: 'orders', subscription: 'loyalty' }]
    messaging: true
    blobs: false
    dependsOn: []
  }
  {
    name: 'invoicing'
    ingress: 'internal'
    database: 'invoicingdb'
    subscriptions: [{ topic: 'orders', subscription: 'invoicing' }]
    messaging: true
    blobs: true
    dependsOn: []
  }
  {
    name: 'notifications'
    ingress: 'none'
    database: 'notificationsdb'
    subscriptions: [{ topic: 'orders', subscription: 'notifications' }, { topic: 'invoices', subscription: 'notifications' }]
    messaging: true
    blobs: false
    dependsOn: []
  }
]

var databaseNames = filter(map(services, s => s.database), d => !empty(d))

var jobs = [
  {
    name: 'traffic'
    resourceName: 'caj-zrnko-traffic-${environmentName}'
    cron: trafficCron
    args: ['traffic', '--Traffic:Duration', '00:01:00']
    replicaTimeout: 300
  }
  {
    name: 'daily-report'
    resourceName: 'caj-zrnko-daily-report-${environmentName}'
    cron: '0 5 * * *'
    args: ['daily-report']
    replicaTimeout: 900
  }
]

// -----------------------------------------------------------------------------
// Zdieľané zdroje
// -----------------------------------------------------------------------------

module monitoring 'modules/monitoring.bicep' = {
  name: 'monitoring'
  params: {
    location: location
    tags: tags
    logAnalyticsName: names.logAnalytics
    appInsightsName: names.appInsights
    dailyQuotaGb: logDailyQuotaGb
  }
}

module identity 'modules/identity.bicep' = {
  name: 'identity'
  params: {
    location: location
    tags: tags
    name: names.identity
  }
}

module registry 'modules/registry.bicep' = {
  name: 'registry'
  params: {
    location: location
    tags: tags
    name: names.registry
    pullPrincipalId: identity.outputs.principalId
  }
}

module sql 'modules/sql.bicep' = {
  name: 'sql'
  params: {
    location: sqlLocation
    tags: tags
    serverName: names.sqlServer
    adminIdentityName: identity.outputs.name
    adminIdentityClientId: identity.outputs.clientId
    databaseNames: databaseNames
    databaseSku: sqlDatabaseSku
    useFreeLimit: sqlUseFreeLimit
  }
}

module serviceBus 'modules/servicebus.bicep' = {
  name: 'servicebus'
  params: {
    location: location
    tags: tags
    name: names.serviceBus
    dataOwnerPrincipalId: identity.outputs.principalId
  }
}

module storage 'modules/storage.bicep' = {
  name: 'storage'
  params: {
    location: location
    tags: tags
    name: names.storage
    blobContributorPrincipalId: identity.outputs.principalId
  }
}

// Redis zatiaľ žiadna služba nepoužíva (žiadny connection string ani rola) - je len medzi zdrojmi.
module redis 'modules/redis.bicep' = {
  name: 'redis'
  params: {
    location: location
    tags: tags
    name: names.redis
  }
}

module containerAppsEnvironment 'modules/containerAppsEnvironment.bicep' = {
  name: 'container-apps-environment'
  params: {
    location: location
    tags: tags
    name: names.containerAppsEnvironment
    logAnalyticsName: monitoring.outputs.logAnalyticsName
  }
}

module staticWebApp 'modules/staticWebApp.bicep' = {
  name: 'static-web-app'
  params: {
    location: staticWebAppLocation
    tags: tags
    name: names.staticWebApp
    sku: staticWebAppSku
  }
}

module dashboard 'modules/dashboard.bicep' = {
  name: 'dashboard'
  params: {
    location: location
    tags: tags
    name: names.dashboard
    environmentName: environmentName
    appInsightsId: monitoring.outputs.appInsightsId
  }
}

resource appInsights 'Microsoft.Insights/components@2020-02-02' existing = {
  name: names.appInsights
  dependsOn: [
    monitoring
  ]
}

// -----------------------------------------------------------------------------
// Konfigurácia aplikácií (env premenné v Aspire konvencii — rovnaké kľúče lokálne aj v Azure)
// -----------------------------------------------------------------------------

var defaultDomain = containerAppsEnvironment.outputs.defaultDomain
var gatewayUrl = 'https://${containerAppName('gateway', environmentName)}.${defaultDomain}'
var storefrontOrigin = 'https://${staticWebApp.outputs.defaultHostname}'
var effectiveChaosKey = empty(chaosKey) ? uniqueString(resourceGroup().id, 'zrnko-chaos') : chaosKey

func serviceUrl(service string, env string, domain string) string =>
  service == 'gateway'
    ? 'https://${containerAppName(service, env)}.${domain}'
    : 'https://${containerAppName(service, env)}.internal.${domain}'

func sqlConnectionString(server string, database string, clientId string) string =>
  'Server=tcp:${server},1433;Database=${database};Authentication=Active Directory Managed Identity;User Id=${clientId};Encrypt=True;TrustServerCertificate=False;Connect Timeout=60'

var commonEnv = [
  { name: 'APPLICATIONINSIGHTS_CONNECTION_STRING', value: appInsights.properties.ConnectionString }
  { name: 'AZURE_CLIENT_ID', value: identity.outputs.clientId }
  { name: 'ASPNETCORE_FORWARDEDHEADERS_ENABLED', value: 'true' }
  { name: 'OTEL_RESOURCE_ATTRIBUTES', value: 'deployment.environment=${environmentName}' }
]

// Service discovery: Aspire číta services__<name>__<endpoint>__<index>.
// Nastavujeme `http` aj `https` endpoint, aby fungovalo `http://catalog` aj `https+http://catalog`.
func discoveryEnv(dependencies array, env string, domain string) array =>
  flatten(map(dependencies, d => [
    { name: 'services__${d}__http__0', value: serviceUrl(d, env, domain) }
    { name: 'services__${d}__https__0', value: serviceUrl(d, env, domain) }
  ]))

var serviceExtraEnv = {
  gateway: [
    // Predpoklad: gateway číta povolené CORS originy z konfigurácie `Cors:AllowedOrigins`.
    { name: 'Cors__AllowedOrigins__0', value: storefrontOrigin }
  ]
  warehouse: [
    { name: 'Chaos__Key', secretRef: 'chaos-key' }
  ]
  invoicing: [
    // pdfUrl v udalosti InvoiceIssued musí ukazovať na verejnú gateway, nie na internú adresu služby.
    { name: 'Invoicing__PublicBaseUrl', value: gatewayUrl }
  ]
}

var serviceSecrets = {
  warehouse: [
    { name: 'chaos-key', value: effectiveChaosKey }
  ]
}

// -----------------------------------------------------------------------------
// Container Apps
// -----------------------------------------------------------------------------

module apps 'modules/containerApp.bicep' = [
  for svc in services: {
    name: 'app-${svc.name}'
    params: {
      location: location
      tags: tags
      name: containerAppName(svc.name, environmentName)
      serviceName: svc.name
      environmentId: containerAppsEnvironment.outputs.id
      identityId: identity.outputs.id
      registryLoginServer: registry.outputs.loginServer
      image: existingApps[?svc.name].?image ?? placeholderImage
      isPlaceholderImage: (existingApps[?svc.name].?image ?? placeholderImage) == placeholderImage
      ingress: svc.ingress
      revisionMode: multipleRevisions && svc.ingress != 'none' ? 'Multiple' : 'Single'
      // V Multiple mode zachovávame traffic tak, ako ho nastavil posledný release (swap/rollback).
      traffic: multipleRevisions ? (existingApps[?svc.name].?traffic ?? []) : []
      minReplicas: minReplicas[svc.name]
      maxReplicas: svc.ingress == 'none' ? 1 : maxReplicas
      serviceBusSubscriptions: svc.subscriptions
      serviceBusNamespace: names.serviceBus
      env: concat(
        commonEnv,
        [{ name: 'OTEL_SERVICE_NAME', value: svc.name }],
        empty(svc.database)
          ? []
          : [
              {
                name: 'ConnectionStrings__${svc.database}'
                value: sqlConnectionString(sql.outputs.fullyQualifiedDomainName, svc.database, identity.outputs.clientId)
              }
            ],
        svc.messaging ? [{ name: 'ConnectionStrings__messaging', value: serviceBus.outputs.fullyQualifiedNamespace }] : [],
        svc.blobs ? [{ name: 'ConnectionStrings__blobs', value: storage.outputs.blobEndpoint }] : [],
        discoveryEnv(svc.dependsOn, environmentName, defaultDomain),
        serviceExtraEnv[?svc.name] ?? []
      )
      secrets: {
        items: serviceSecrets[?svc.name] ?? []
      }
    }
  }
]

// -----------------------------------------------------------------------------
// Container Apps Jobs
// -----------------------------------------------------------------------------

var jobEnv = concat(
  commonEnv,
  [
    { name: 'ConnectionStrings__blobs', value: storage.outputs.blobEndpoint }
    {
      name: 'ConnectionStrings__ordersdb'
      value: sqlConnectionString(sql.outputs.fullyQualifiedDomainName, 'ordersdb', identity.outputs.clientId)
    }
  ],
  discoveryEnv(['gateway', 'orders'], environmentName, defaultDomain)
)

module scheduledJobs 'modules/containerAppJob.bicep' = [
  for job in jobs: {
    name: 'job-${job.name}'
    params: {
      location: location
      tags: tags
      name: job.resourceName
      jobName: job.name
      environmentId: containerAppsEnvironment.outputs.id
      identityId: identity.outputs.id
      registryLoginServer: registry.outputs.loginServer
      image: existingApps[?'job-${job.name}'].?image ?? placeholderJobImage
      isPlaceholderImage: (existingApps[?'job-${job.name}'].?image ?? placeholderJobImage) == placeholderJobImage
      cronExpression: job.cron
      args: job.args
      replicaTimeout: job.replicaTimeout
      env: concat(jobEnv, [{ name: 'OTEL_SERVICE_NAME', value: 'jobs-${job.name}' }])
    }
    dependsOn: [
      apps
    ]
  }
]

// -----------------------------------------------------------------------------
// Outputs (čítajú ich workflowy a scripts/)
// -----------------------------------------------------------------------------

output environmentName string = environmentName
output gatewayFqdn string = apps[0].outputs.fqdn
output gatewayUrl string = gatewayUrl
output staticWebAppName string = staticWebApp.outputs.name
output storefrontUrl string = storefrontOrigin
output acrName string = registry.outputs.name
output acrLoginServer string = registry.outputs.loginServer
output containerAppsEnvironmentName string = containerAppsEnvironment.outputs.name
output containerAppsDefaultDomain string = defaultDomain
output managedIdentityClientId string = identity.outputs.clientId
output redisHostName string = redis.outputs.hostName
output dashboardId string = dashboard.outputs.id
output sqlServerFqdn string = sql.outputs.fullyQualifiedDomainName
output serviceBusNamespace string = serviceBus.outputs.fullyQualifiedNamespace
output blobEndpoint string = storage.outputs.blobEndpoint
output appInsightsName string = monitoring.outputs.appInsightsName
output containerApps array = [for (svc, i) in services: {
  service: svc.name
  name: apps[i].outputs.name
  fqdn: apps[i].outputs.fqdn
}]
output jobNames array = [for (job, i) in jobs: scheduledJobs[i].outputs.name]
