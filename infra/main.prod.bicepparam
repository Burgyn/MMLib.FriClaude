using './main.bicep'

// Produkcia: gateway/catalog/orders po 2 replikách (aby Application Insights ukázal viac
// inštancií na Application Map), Multiple revision mode pre staging revízie + swap.

param environmentName = 'prod'

param minReplicas = {
  gateway: 0
  catalog: 0
  orders: 0
  warehouse: 0
  loyalty: 0
  invoicing: 0
  notifications: 0
}

param maxReplicas = 5

param multipleRevisions = true

param logDailyQuotaGb = 2

param existingApps = json(readEnvironmentVariable('ZRNKO_EXISTING_APPS', '{}'))

param chaosKey = readEnvironmentVariable('ZRNKO_CHAOS_KEY', '')

// Subscription VS 50 má vytváranie SQL serverov obmedzené vo West aj North Europe (RegionDoesNotAllowProvisioning). France Central je dostupný a najbližšie k appkám vo West Europe.
param sqlLocation = 'francecentral'
