using './main.bicep'

// Produkcia: gateway/catalog/orders po 2 replikách (aby Application Insights ukázal viac
// inštancií na Application Map), Multiple revision mode pre staging revízie + swap.

param environmentName = 'prod'

param minReplicas = {
  gateway: 2
  catalog: 2
  orders: 2
  warehouse: 1
  loyalty: 1
  invoicing: 1
  notifications: 1
}

param maxReplicas = 5

param multipleRevisions = true

param logDailyQuotaGb = 2

param existingApps = json(readEnvironmentVariable('ZRNKO_EXISTING_APPS', '{}'))

param chaosKey = readEnvironmentVariable('ZRNKO_CHAOS_KEY', '')
