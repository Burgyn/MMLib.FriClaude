using './main.bicep'

// Test prostredie: lacné, jedna replika na službu, single revision mode
// (každý deploy hneď nahradí bežiacu verziu).

param environmentName = 'test'

param minReplicas = {
  gateway: 0
  catalog: 0
  orders: 0
  warehouse: 0
  loyalty: 0
  invoicing: 0
  notifications: 0
}

param maxReplicas = 2

param multipleRevisions = false

param logDailyQuotaGb = 1
// Test sa naživo neukazuje - free tier stačí, aj keď sa databázy uspávajú (prod ostáva Basic).
param sqlUseFreeLimit = true

// Aktuálne image/traffic nasadených appiek — plní ich infra.yml cez scripts/get-app-state.sh.
param existingApps = json(readEnvironmentVariable('ZRNKO_EXISTING_APPS', '{}'))

param chaosKey = readEnvironmentVariable('ZRNKO_CHAOS_KEY', '')

// Subscription VS 50 má vytváranie SQL serverov obmedzené vo West aj North Europe (RegionDoesNotAllowProvisioning). France Central je dostupný a najbližšie k appkám vo West Europe.
param sqlLocation = 'francecentral'
