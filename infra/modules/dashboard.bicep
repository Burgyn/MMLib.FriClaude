// Prevádzkový dashboard tímu v Azure portáli: biznis (objednávky, tržby, zákazníci) a zdravie služieb
// (záťaž, latencia, chyby, závislosti). Všetky dlaždice sú KQL nad Application Insights, časový rozsah
// sa riadi filtrom dashboardu (predvolene 24 h).

param location string
param tags object
param name string
param environmentName string
param appInsightsId string

// Krátky názov služby z cloud_RoleName (ca-zrnko-orders-prod -> orders).
var service = 'extend Sluzba = replace_regex(cloud_RoleName, @\'^ca-zrnko-(.+)-(test|prod)$\', @\'\\1\')'
var bucket = '15m'

var header = '''
**Ako čítať dashboard**

- **Biznis** - objednávky, tržby a unikátni zákazníci (pseudonym z e-mailu, nie e-mail).
- **Zdravie** - záťaž, latencia (p95) a chybovosť po službách.
- **Detail** - súhrn služieb, závislosti (SQL, HTTP, Service Bus, Blob) a najčastejšie výnimky.

Služby škálujú na nulu: prázdny graf v noci je v poriadku, výpadok počas dema nie.
'''

var tiles = [
  {
    x: 0, y: 3, w: 6, h: 4
    title: 'Objednávky'
    subtitle: 'úspešne vytvorené, za ${bucket}'
    chart: 'StackedColumn'
    query: 'customMetrics\n| where name == "zrnko.orders.placed"\n| summarize Objednavky = sum(valueSum) by bin(timestamp, ${bucket})\n| order by timestamp asc'
    yAxis: [{ name: 'Objednavky', type: 'real' }]
    splitBy: []
  }
  {
    x: 6, y: 3, w: 6, h: 4
    title: 'Tržby (EUR)'
    subtitle: 'súčet hodnoty objednávok, za ${bucket}'
    chart: 'StackedColumn'
    query: 'customMetrics\n| where name == "zrnko.orders.value"\n| summarize Trzby = round(sum(valueSum), 2) by bin(timestamp, ${bucket})\n| order by timestamp asc'
    yAxis: [{ name: 'Trzby', type: 'real' }]
    splitBy: []
  }
  {
    x: 12, y: 3, w: 6, h: 4
    title: 'Unikátni zákazníci'
    subtitle: 'zákazníci s objednávkou, za ${bucket}'
    chart: 'Line'
    query: 'requests\n| extend Zakaznik = tostring(customDimensions["zrnko.customer"])\n| where isnotempty(Zakaznik)\n| summarize Zakaznici = dcount(Zakaznik) by bin(timestamp, ${bucket})\n| order by timestamp asc'
    yAxis: [{ name: 'Zakaznici', type: 'long' }]
    splitBy: []
  }
  {
    x: 0, y: 7, w: 6, h: 4
    title: 'Requesty podľa služby'
    subtitle: 'počet, za ${bucket}'
    chart: 'Line'
    query: 'requests\n| ${service}\n| summarize Requesty = count() by bin(timestamp, ${bucket}), Sluzba\n| order by timestamp asc'
    yAxis: [{ name: 'Requesty', type: 'long' }]
    splitBy: [{ name: 'Sluzba', type: 'string' }]
  }
  {
    x: 6, y: 7, w: 6, h: 4
    title: 'Latencia p95 (ms)'
    subtitle: '95 % requestov je rýchlejších'
    chart: 'Line'
    query: 'requests\n| ${service}\n| summarize p95 = round(percentile(duration, 95), 0) by bin(timestamp, ${bucket}), Sluzba\n| order by timestamp asc'
    yAxis: [{ name: 'p95', type: 'real' }]
    splitBy: [{ name: 'Sluzba', type: 'string' }]
  }
  {
    x: 12, y: 7, w: 6, h: 4
    title: 'Chybovosť (%)'
    subtitle: 'neúspešné requesty podľa služby'
    chart: 'Line'
    query: 'requests\n| ${service}\n| summarize Chybovost = round(100.0 * countif(success == false) / count(), 1) by bin(timestamp, ${bucket}), Sluzba\n| order by timestamp asc'
    yAxis: [{ name: 'Chybovost', type: 'real' }]
    splitBy: [{ name: 'Sluzba', type: 'string' }]
  }
  {
    x: 0, y: 11, w: 9, h: 4
    title: 'Služby'
    subtitle: 'súhrn za zvolené obdobie'
    chart: ''
    query: 'requests\n| ${service}\n| summarize Requesty = count(), p50 = round(percentile(duration, 50), 0), p95 = round(percentile(duration, 95), 0), Chyby = countif(success == false) by Sluzba\n| extend Chybovost = round(100.0 * Chyby / Requesty, 1)\n| order by Requesty desc'
    yAxis: []
    splitBy: []
  }
  {
    x: 9, y: 11, w: 9, h: 4
    title: 'Závislosti'
    subtitle: 'SQL, HTTP, Service Bus, Blob'
    chart: ''
    query: 'dependencies\n| summarize Volania = count(), p95 = round(percentile(duration, 95), 0), Chyby = countif(success == false) by Typ = type\n| order by Volania desc'
    yAxis: []
    splitBy: []
  }
  {
    x: 0, y: 15, w: 9, h: 4
    title: 'Odmietnuté objednávky'
    subtitle: 'chýba tovar alebo nedostupná služba'
    chart: 'StackedColumn'
    query: 'customMetrics\n| where name == "zrnko.orders.rejected"\n| extend Dovod = tostring(customDimensions["reason"])\n| summarize Odmietnute = sum(valueSum) by bin(timestamp, ${bucket}), Dovod\n| order by timestamp asc'
    yAxis: [{ name: 'Odmietnute', type: 'real' }]
    splitBy: [{ name: 'Dovod', type: 'string' }]
  }
  {
    x: 9, y: 15, w: 9, h: 4
    title: 'Najčastejšie výnimky'
    subtitle: 'top 10 podľa typu a služby'
    chart: ''
    query: 'exceptions\n| ${service}\n| summarize Pocet = count(), Posledna = max(timestamp) by Typ = type, Sluzba\n| top 10 by Pocet'
    yAxis: []
    splitBy: []
  }
]

var headerPart = {
  position: { x: 0, y: 0, colSpan: 18, rowSpan: 3 }
  metadata: {
    inputs: []
    type: 'Extension/HubsExtension/PartType/MarkdownPart'
    settings: {
      content: {
        content: header
        title: 'Zrnko · ${environmentName}'
        subtitle: 'Prevádzkový dashboard'
        markdownSource: 1
      }
    }
  }
}

var logParts = map(tiles, t => {
  position: { x: t.x, y: t.y, colSpan: t.w, rowSpan: t.h }
  metadata: {
    type: 'Extension/Microsoft_OperationsManagementSuite_Workspace/PartType/LogsDashboardPart'
    inputs: concat(
      [
        { name: 'resourceTypeMode', isOptional: true }
        { name: 'ComponentId', isOptional: true }
        { name: 'Scope', value: { resourceIds: [appInsightsId] }, isOptional: true }
        { name: 'PartId', value: guid(name, t.title), isOptional: true }
        { name: 'Version', value: '2.0', isOptional: true }
        { name: 'TimeRange', value: 'P1D', isOptional: true }
        { name: 'DashboardId', isOptional: true }
        { name: 'DraftRequestParameters', isOptional: true }
        { name: 'Query', value: t.query, isOptional: true }
        { name: 'ControlType', value: empty(t.chart) ? 'AnalyticsGrid' : 'FrameControlChart', isOptional: true }
        { name: 'PartTitle', value: t.title, isOptional: true }
        { name: 'PartSubTitle', value: t.subtitle, isOptional: true }
        { name: 'IsQueryContainTimeRange', value: false, isOptional: true }
      ],
      empty(t.chart)
        ? []
        : [
            { name: 'SpecificChart', value: t.chart, isOptional: true }
            {
              name: 'Dimensions'
              value: {
                xAxis: { name: 'timestamp', type: 'datetime' }
                yAxis: t.yAxis
                splitBy: t.splitBy
                aggregation: 'Sum'
              }
              isOptional: true
            }
            { name: 'LegendOptions', value: { isEnabled: true, position: 'Bottom' }, isOptional: true }
          ]
    )
    settings: {
      content: {
        PartTitle: t.title
        PartSubTitle: t.subtitle
      }
    }
  }
})

resource dashboard 'Microsoft.Portal/dashboards@2020-09-01-preview' = {
  name: name
  location: location
  tags: union(tags, { 'hidden-title': 'Zrnko · ${environmentName}' })
  properties: {
    lenses: [
      {
        order: 0
        parts: concat([headerPart], logParts)
      }
    ]
    metadata: {
      model: {
        timeRange: {
          value: { relative: { duration: 24, timeUnit: 1 } }
          type: 'MsPortalFx.Composition.Configuration.ValueTypes.TimeRange'
        }
        filterLocale: { value: 'sk-sk' }
        filters: {
          value: {
            MsPortalFx_TimeRange: {
              model: { format: 'local', granularity: 'auto', relative: '24h' }
              displayCache: { name: 'Local Time', value: 'Past 24 hours' }
            }
          }
        }
      }
    }
  }
}

output id string = dashboard.id
output name string = dashboard.name
