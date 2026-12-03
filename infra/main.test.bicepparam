using './main.bicep'

// Test prostredie: lacné, jedna replika na službu, single revision mode
// (každý deploy hneď nahradí bežiacu verziu).

param environmentName = 'test'

param minReplicas = {
  gateway: 1
  catalog: 1
  orders: 1
  warehouse: 1
  loyalty: 1
  invoicing: 1
  notifications: 1
}

param maxReplicas = 2

param multipleRevisions = false

param logDailyQuotaGb = 1

// Aktuálne image/traffic nasadených appiek — plní ich infra.yml cez scripts/get-app-state.sh.
param existingApps = json(readEnvironmentVariable('ZRNKO_EXISTING_APPS', '{}'))

param chaosKey = readEnvironmentVariable('ZRNKO_CHAOS_KEY', '')
