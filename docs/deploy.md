# Nasadenie Zrnka do Azure

Tento dokument popisuje infraštruktúru (`infra/`), CI/CD (`.github/workflows/`) a pomocné skripty
(`scripts/`). Kontrakt medzi službami je v [demo-contract.md](demo-contract.md).

## Architektúra

```mermaid
flowchart LR
    user([Zákazník]) --> swa["Static Web App<br/>stapp-zrnko-&lt;env&gt;<br/><i>Angular storefront</i>"]
    user -- "/api/**" --> gw

    subgraph cae["Container Apps environment · cae-zrnko-&lt;env&gt;"]
        gw["gateway<br/><i>YARP, external ingress</i>"]
        catalog["catalog"]
        orders["orders"]
        warehouse["warehouse"]
        loyalty["loyalty"]
        invoicing["invoicing"]
        notifications["notifications<br/><i>bez ingressu</i>"]
        jtraffic[["job: traffic<br/>ručne"]]
        jreport[["job: daily-report<br/>0 5 * * *"]]
    end

    gw --> catalog & orders & warehouse & loyalty & invoicing
    catalog --> warehouse
    orders --> catalog & warehouse & invoicing
    jtraffic --> gw

    orders -- OrderPlaced --> sbOrders{{"topic orders"}}
    sbOrders --> loyalty & invoicing & notifications
    invoicing -- InvoiceIssued --> sbInvoices{{"topic invoices"}}
    sbInvoices --> notifications

    subgraph data["Dáta"]
        sql[("Azure SQL<br/>catalogdb · ordersdb · warehousedb<br/>loyaltydb · invoicingdb · notificationsdb")]
        blob[("Storage<br/>products · invoices · reports")]
    end

    catalog & orders & warehouse & loyalty & invoicing & notifications --> sql
    catalog & invoicing & jreport --> blob

    id(["id-zrnko-&lt;env&gt;<br/>managed identity"]) -. AcrPull .-> acr[("ACR<br/>zrnko-*")]
    id -. Entra admin .-> sql
    id -. Data Owner .-> sbOrders
    id -. Blob Data Contributor .-> blob

    cae -. OpenTelemetry .-> appi["Application Insights<br/>+ Log Analytics"]
```

Všetky aplikácie používajú **jednu user-assigned managed identity** `id-zrnko-<env>`. V kóde ani
v konfigurácii nie je žiadne heslo, kľúč ani SAS token — SQL, Service Bus, Storage aj ACR overujú
identitu cez Entra ID (`AZURE_CLIENT_ID` + Aspire klientske integrácie).

## Zdroje a prečo

Jedno prostredie = jedna resource group (`rg-zrnko-test`, `rg-zrnko-prod`), jedna šablóna
`infra/main.bicep`, rozdiely sú len v `infra/main.<env>.bicepparam`.

| Zdroj | Názov | Prečo práve takto |
|---|---|---|
| Log Analytics | `log-zrnko-<env>` | Centrálne logy, denný strop ingestu (1–2 GB) chráni rozpočet. |
| Application Insights | `appi-zrnko-<env>` | Workspace-based; Application Map, distribuované trace cez všetky služby. |
| Managed identity | `id-zrnko-<env>` | Jedna identita pre všetky appky: AcrPull, Service Bus Data Owner, Storage Blob Data Contributor, Entra admin SQL. |
| Container Registry | `crzrnko<env><suffix>` | Basic, admin user vypnutý. Image sa buildí **raz** do test ACR a do prod sa kopíruje `az acr import` (rovnaký digest). |
| Azure SQL | `sql-zrnko-<env>-<suffix>` | Entra-only autentifikácia, 6 databáz: v teste **free tier** (serverless, uspáva sa), v prod **Basic (5 DTU)** — viď nižšie. Beží v regióne podľa `sqlLocation` (France Central): subscription nedovolí vytvoriť SQL server vo West ani North Europe (`RegionDoesNotAllowProvisioning`). Región servera sa po vytvorení nedá zmeniť: zmena `sqlLocation` vytvorí nový, prázdny server (suffix názvu závisí aj od regiónu). |
| Service Bus | `sbns-zrnko-<env>-<suffix>` | Standard (Basic nemá topics). Topics `orders`, `invoices` + subscriptions. SAS vypnuté. |
| Storage | `stzrnko<env><suffix>` | Kontajnery `products` (verejné čítanie fotiek), `invoices`, `reports`. Shared key vypnutý, TLS 1.2. |
| Azure Managed Redis | `redis-zrnko-<env>-<suffix>` | `Balanced_B0` bez HA, len Entra ID. Zatiaľ ho žiadna služba nepoužíva - viď nižšie. |
| Dashboard | `dash-zrnko-<env>` | Prevádzkový dashboard tímu v portáli (KQL nad Application Insights) - viď nižšie. |
| Container Apps env | `cae-zrnko-<env>` | Workload profiles, len Consumption profil — platí sa za reálne využitie. |
| Container Apps | `ca-zrnko-<služba>-<env>` | gateway (external), 5× internal API, notifications bez ingressu. **Škálujú na nulu**: HTTP služby prebudí request, loyalty/invoicing/notifications správa v ich Service Bus subscription (KEDA, prihlásenie managed identity). Health probes `/alive` a `/health`. |
| Container Apps Jobs | `caj-zrnko-traffic-<env>`, `caj-zrnko-daily-report-<env>` | `traffic` sa spúšťa len ručne (parameter `trafficCron`, prázdny = ručne), aby neprebúdzal appky a databázy; `daily-report` cron `0 5 * * *`. |
| Static Web App | `stapp-zrnko-<env>` | Free tier, globálne CDN, `config.json` s URL gateway sa generuje pri deployi. |

Globálne unikátne názvy majú 5-znakový deterministický suffix (`uniqueString` zo subscription + RG),
takže opakované nasadenie nevytvorí nové zdroje.

### Prečo SQL Basic a nie serverless

Zadanie znelo „General Purpose serverless s auto-pause alebo elastic pool, ak je lacnejší“. Ani jedno
nie je pre toto demo najlacnejšie:

- **Serverless** sa po 15+ minútach nečinnosti uspí a prvý request potom čaká na prebudenie.
  Kým beží simulácia nákupov, databázy sú online nonstop na min. 0,5 vCore ≈ 6 × ~190 USD/mesiac.
- **Elastic pool** Basic 50 eDTU ≈ 75 USD/mesiac.
- **6 × Basic (5 DTU, 2 GB)** ≈ 6 × 5 USD = **~30 USD/mesiac** a pre demo záťaž výkon stačí.
- Free offer (100 000 vCore-s/mesiac) je obmedzený na 10 databáz na subscription (viď nižšie).

SKU je parameter `sqlDatabaseSku`, takže prechod na S0 alebo elastic pool je jednoriadková zmena.

## Odhad nákladov

Hrubý odhad pre West Europe (SQL vo France Central, ceny porovnateľné), pay-as-you-go ceny, USD, bez reálnych dát z Cost Management.
**Predpoklady:** všetky appky škálujú na nulu a väčšinu času nebežia (demo sa ukazuje pár hodín),
`traffic` job beží len ručne, telemetria pár GB mesačne.

| Položka | test | prod | Poznámka |
|---|---:|---:|---|
| Container Apps + Jobs | ~0-5 | ~0-5 | bez replík sa neplatí; mesačný free grant pokryje krátke dema |
| Azure SQL | 0 | ~30 | test free tier (po minutí limitu sa do konca mesiaca vypne), prod 6× Basic platí stále |
| Service Bus Standard | ~10 | ~10 | základný poplatok |
| Container Registry Basic | ~5 | ~5 | |
| Log Analytics + App Insights | ~5 | ~5 | denný strop 1 / 2 GB |
| Storage, Static Web App (Free) | <1 | <1 | |
| Azure Managed Redis Balanced_B0 | ~14 | ~14 | bez HA, 0,019 USD/h, platí sa stále (neškáluje na nulu); appka ho zatiaľ nepoužíva |
| **Spolu** | **~34** | **~69** | **~3,4 USD/deň za obe prostredia** |

Škálovanie na nulu platí pre revízie vytvorené z aktuálneho Bicepu. Staršie revízie v prod
(`production`, `previous`) si nechávajú pôvodné minimum replík, kým ich release nenahradí
a `scripts/release.sh cleanup` nedeaktivuje.

Kedy sa platí viac: počas simulácie nákupov a pri ručne zapnutých replikách (0,25 vCPU / 0,5 GiB
replika ≈ 0,5 USD/deň). Studený štart: prvý request po nečinnosti trvá niekoľko sekúnd, pred
ukážkou appku otvor (alebo spusti krátku simuláciu na `/ops/traffic`).

### Free Azure SQL len v teste

Free tier má limit **10 databáz na subscription** (Zrnko potrebuje 2 × 6) a databáza sa po
15 minútach nečinnosti uspí - prvý request potom čaká na jej prebudenie. Preto je free len test
(`sqlUseFreeLimit = true` v `main.test.bicepparam`), ktorý sa naživo neukazuje. Prod ostáva na Basic.
Free tier sa dá zapnúť len pri vytvorení databázy - existujúcu Basic databázu neprevedie.
Elastic pool sa nevyplatí: najmenší Basic pool (50 eDTU) ≈ 75 USD/mesiac a free databázy v ňom byť nemôžu.

### Dashboard

`infra/modules/dashboard.bicep` vytvorí v každom prostredí zdieľaný dashboard **Zrnko · <env>**
(portál → Dashboard → Browse all dashboards, alebo zdroj `dash-zrnko-<env>` v RG). Dlaždice:

- **Biznis:** objednávky, tržby (EUR), unikátni zákazníci s objednávkou, odmietnuté objednávky podľa dôvodu.
- **Zdravie:** requesty, latencia p95 a chybovosť po službách.
- **Detail:** súhrn služieb (p50, p95, chyby), závislosti (SQL, HTTP, Service Bus, Blob), top výnimky.

Zákazníka identifikuje span atribút `zrnko.customer` na `POST /api/orders` - skrátený SHA-256
normalizovaného e-mailu, nie e-mail. Je to pseudonym, nie anonymizácia (známy e-mail sa dá spätne
overiť); v reálnej prevádzke by to bol HMAC s tajným kľúčom. Dashboard sa mení len cez Bicep: úpravy v portáli prepíše
ďalší infra deploy.

### Redis

Redis je **Azure Managed Redis** (`infra/modules/redis.bicep`), nie Azure Cache for Redis - tá je
na dôchodku a novým zákazníkom už nové cache nevytvorí. Najmenší SKU `Balanced_B0` (0,5 GB) bez
vysokej dostupnosti, prístupové kľúče vypnuté (len Entra ID). Žiadna služba ho zatiaľ nepoužíva,
preto nemá connection string v appkách ani rolu pre managed identity. Hostname je vo výstupe
`redisHostName`. V subscription musí byť zaregistrovaný provider `Microsoft.Cache`: nové
subscription to dostanú cez `scripts/bootstrap-azure.sh`, už nastavené treba zaregistrovať ručne
(`az provider register -n Microsoft.Cache --wait`) pred nasadením infra - GitHub identita má
Contributor len na RG a provider zaregistrovať nevie (`MissingSubscriptionRegistration`).

## Jednorazové nastavenie

Predpoklady: `az` (≥ 2.77), `gh`, `jq`, prístup Owner (alebo Contributor + User Access
Administrator) do subscription.

1. **Prihlásenie**

   ```bash
   az login
   gh auth login
   ```

2. **Bootstrap Azure ↔ GitHub** (idempotentný, dá sa spustiť opakovane)

   ```bash
   scripts/bootstrap-azure.sh \
     --subscription <SUBSCRIPTION_ID> \
     --repo <owner>/<repo> \
     --location westeurope \
     --approver-self \
     --expires-on 2026-12-11
   ```

   `--location` určuje región resource groups a appiek; SQL ide do regiónu podľa `sqlLocation` v `infra/main.<env>.bicepparam`.

   Voliteľné: `--approver-self` - nasadenia do production schvaľuješ ty; `--expires-on` - v ten
   deň o 20:00 workflow Teardown obe prostredia zmaže (pozri [Zrušenie prostredí](#zrušenie-prostredí)).

   Skript vytvorí:
   - resource groups `rg-zrnko-test` a `rg-zrnko-prod`,
   - pre každé prostredie identitu pre GitHub Actions — **default user-assigned managed identity**
     `id-zrnko-github-<env>` s federated credentials (OIDC). Na to stačia práva na úrovni resource
     group, netreba práva v Entra ID,
   - role: `Contributor` + `Role Based Access Control Administrator` **s podmienkou**, že deployer
     smie priraďovať len roly AcrPull, Service Bus Data Owner a Storage Blob Data Contributor
     (presne tie, ktoré priraďuje Bicep). Prod deployer má navyše Reader + AcrPull na
     `rg-zrnko-test` (import otestovaných image),
   - GitHub environments `test` a `production` (obe len z vetvy `main`) a secrets
     `AZURE_CLIENT_ID`, `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID` (repo-level = test identita
     pre joby bez environment; environment-level pre `test` a `production`).

   **Fallback — app registration:** `--mode app` vytvorí namiesto managed identity Entra app
   registration + service principal. Vyžaduje právo vytvárať app registrations; ak ho nemáš
   (častý prípad vo firemnom tenante), musí skript spustiť admin.

   Federated credentials (subjects):

   | Identita | Subject | Používa |
   |---|---|---|
   | test | `repo:<owner>/<repo>:environment:test` | Infra/Deploy → test |
   | test | `repo:<owner>/<repo>:ref:refs/heads/main` | Prepare release, build image (bez environment) |
   | prod | `repo:<owner>/<repo>:environment:production` | Infra/Deploy/Rollback → prod |

3. **Ručne v GitHube**
   - Settings → Environments → `production` → **Required reviewers** (ak si nepoužil `--approver-self`).
     Pri privátnom repe vyžaduje GitHub Team/Enterprise.
   - Voliteľne secret `ANTHROPIC_API_KEY` (AI review PR; bez neho sa job korektne preskočí).
   - Voliteľne secret `CHAOS_KEY` (hlavička `X-Chaos-Key` pre `/api/warehouse/chaos`). Bez neho sa
     kľúč vygeneruje deterministicky; zistíš ho takto:
     `az containerapp secret show -n ca-zrnko-warehouse-<env> -g rg-zrnko-<env> --secret-name chaos-key --query value -o tsv`
   - Settings → Branches → ochrana `main` s povinnými checkmi z CI (odporúčané).

4. **Prvé nasadenie**

   ```bash
   gh workflow run infra.yml -f environment=test     # alebo push zmeny v infra/ do main
   gh workflow run infra.yml -f environment=prod     # čaká na schválenie
   gh workflow run deploy.yml                        # build image + test + prod
   gh workflow run infra.yml -f environment=prod     # (a test) ešte raz — zapne health probes
   ```

   Pri prvom infra deployi ešte nie sú v ACR naše image, preto Container Apps bežia na verejnom
   placeholder image `mcr.microsoft.com/dotnet/samples:aspnetapp` (počúva tiež na 8080) a jobs na
   `mcr.microsoft.com/k8se/quickstart-jobs`. Placeholder nemá `/alive` a `/health`, preto sa HTTP
   probes zapnú až pri ďalšom infra deployi, keď už beží reálny image.

## Workflowy

| Workflow | Spúšťa sa | Čo robí |
|---|---|---|
| **CI** (`ci.yml`) | PR, push do `main` | Paralelne: .NET build (`-warnaserror`) + unit testy s reportom, frontend lint/test/build, Bicep build/lint; potom integračné testy (celý stack cez Aspire AppHost v Dockeri, TeaPie + Playwright). Na PR aj dependency review. |
| **CodeQL** (`codeql.yml`) | PR, push, týždenne | Statická bezpečnostná analýza C#, TypeScript a GitHub Actions. |
| **AI review** (`ai-review.yml`) | PR | Claude Code Action urobí review po slovensky podľa `CLAUDE.md`. Bez `ANTHROPIC_API_KEY` sa preskočí. |
| **Infra** (`infra.yml`) | push do `infra/**`, ručne | Validate → test (what-if + deploy) → production (schválenie, what-if + deploy). |
| **Deploy** (`deploy.yml`) | po úspešnom CI na `main`, ručne | Release notes → build image raz → test → smoke → production: staging → smoke → swap. Release notes (`scripts/release-notes.sh`) sú v súhrne behu, aj pri schvaľovaní produkcie: zoznam PR od commitu posledného úspešného prod nasadenia z histórie Deploy (ručný rollback mimo pipeline nevidí). Ich chyba release nezastaví. |
| **Rollback** (`rollback.yml`) | ručne | Prepne prod traffic späť na predchádzajúcu revíziu. |
| **Teardown** (`teardown.yml`) | denne 20:00 SEČ, ručne | Zmaže `rg-zrnko-test` a `rg-zrnko-prod`, keď nastane dátum v ich tagu `expiresOn`. Potom sa sám vypne. |

Infra deploy si pred nasadením načíta aktuálne image a rozdelenie trafficu Container Apps
(`scripts/get-app-state.sh`) a pošle ich do Bicep — infra zmena tak **neprepíše** verziu nasadenú
release pipeline-om ani neprepne produkčný traffic. Infra aj Deploy zdieľajú concurrency skupiny
`azure-test` / `azure-prod`, takže nikdy nebežia nad rovnakým prostredím súčasne.

## Release do produkcie: staging revízia a swap

Prod Container Apps (okrem `notifications`) bežia v **Multiple revision mode**. Každý release
vytvorí novú revíziu `<app>--v<run>-<sha7>` (napr. `ca-zrnko-catalog-prod--v42-1a2b3c4`).

```mermaid
sequenceDiagram
    autonumber
    participant GH as GitHub Actions
    participant ACR as ACR prod
    participant CA as Container Apps (prod)
    participant U as Zákazníci

    GH->>ACR: az acr import (image z test ACR, tag = SHA)
    loop warehouse → loyalty → invoicing → catalog → orders → gateway
        GH->>CA: nová revízia, 0 % trafficu, label "staging"
        Note over CA: volá staging revízie svojich závislostí
    end
    GH->>CA: smoke testy na https://ca-zrnko-gateway-prod---staging.…
    U->>CA: stále 100 % na starú verziu (label "production")
    GH->>CA: Swap: 100 % → nová revízia, labely production / previous
    GH->>CA: notifications + jobs na novú verziu
    GH->>CA: smoke testy produkcie, deaktivácia starších revízií
```

1. **Promote images** — `az acr import` skopíruje presne ten image, ktorý prešiel testom.
2. **Staging revízie** — pre každú HTTP službu sa traffic najprv „pripne“ na aktuálnu revíziu
   (nie na *latest*) a vytvorí sa nová revízia na 0 % s labelom `staging`. Staging revízia
   volá **staging revízie svojich závislostí** (cez revision FQDN), takže smoke test cez staging
   gateway prejde celým novým releasom — nad produkčnými dátami, ale bez zákazníkov.
3. **Smoke test staging** — `scripts/smoke-test.sh` volá len čítacie endpointy cez
   `https://ca-zrnko-gateway-prod---staging.<domain>`.
4. **Swap: staging → production** — traffic 100 % na novú revíziu (gateway ako posledná), label
   `production` sa presunie na novú revíziu, stará dostane label `previous` a **ostáva aktívna**.
5. `notifications` (bez ingressu, single revision mode) a jobs sa aktualizujú až po swape.
6. Smoke test produkcie, storefront dostane nový `config.json`, staršie revízie než `previous` sa
   deaktivujú (neplatí sa za ne, dajú sa znovu aktivovať).

Ak staging smoke test zlyhá, production sa nezmení a staging revízie sa deaktivujú.

### Rollback

Workflow **Rollback** (Actions → Rollback → Run workflow):

- bez parametra prepne všetky HTTP služby na revíziu s labelom `previous`,
- s parametrom `release` (napr. `v41-1a2b3c4`) na konkrétny release — ak je revízia neaktívna,
  najprv ju aktivuje,
- labely `production` ↔ `previous` sa vymenia (druhý rollback = späť na novšiu verziu),
- `notifications` a jobs dostanú image rovnakého releasu, nakoniec beží smoke test.

Rollback nerobí rebuild ani nový deploy — je to len zmena routovania, trvá desiatky sekúnd.
Pozor: databázové migrácie sa nevracajú (EF Core migrácie musia byť spätne kompatibilné).

Lokálne (s `az login`) to isté: `scripts/release.sh rollback prod [suffix]`.

## Zrušenie prostredí

### Automaticky (dátum spotreby)

Bootstrap s `--expires-on YYYY-MM-DD` (len v režime `--mode identity`, dátum nesmie byť v minulosti)
dá obom resource groups tag `expiresOn` a vytvorí GitHub environment `teardown` (len z `main`, bez
schvaľovania). Workflow **Teardown** beží každý deň o 19:00 UTC (v zime 20:00, v lete 21:00) a v deň
`expiresOn` alebo neskôr zmaže obe resource groups, každú jej vlastnou identitou. GitHub môže
plánovaný beh oneskoriť, zvyčajne o pár minút.

Opakovaný beh bootstrapu bez `--expires-on` existujúci dátum zachová. Ak RG tag `expiresOn` stratí,
Teardown skončí chybou (červený beh + e-mail), aby sa na to neprišlo až po mesiaci.

Identity pre GitHub Actions sú v tých istých resource groups a majú práva len na ne, nie na celú
subscription. Po zmazaní teda pipeline nemá ako sa do Azure prihlásiť a nič nové nevytvorí,
ani keby ju niekto spustil. Znova to otvorí len ďalší beh bootstrapu účtom s právami Owner.
Keď sú obe RG preč, Teardown sa sám vypne. Ak ich zmažeš ručne, vypni ho:
`gh workflow disable teardown.yml`.

> Pozor: job s `environment: teardown` dostane token produkčnej identity bez schvaľovania
> (inak by sa produkcia v noci nezmazala). Je to bezpečné len preto, že environment povolí
> iba vetvu `main` a do nej pushuje len vlastník repozitára.

Ručne: Actions → Teardown → Run workflow, `dry_run` len vypíše, čo by sa stalo, `force` zmaže hneď.
Dátum sa dá posunúť zmenou tagu `expiresOn` na resource groups.

### Ručne

```bash
az group delete -n rg-zrnko-test --yes --no-wait
az group delete -n rg-zrnko-prod --yes --no-wait
```

Zmaže všetko vrátane identít pre GitHub Actions (`id-zrnko-github-<env>`). Pri `--mode app` zostane
app registration — zmaž ju cez `az ad app delete --id <appId>`. GitHub environments a secrets
zmaž v Settings repozitára (alebo `gh api -X DELETE repos/<owner>/<repo>/environments/<name>`).

## Súbory

```
infra/
  main.bicep                  orchestrácia jedného prostredia
  main.test.bicepparam        test: 1 replika, single revision mode
  main.prod.bicepparam        prod: 2 repliky gateway/catalog/orders, multiple revision mode
  bicepconfig.json            pravidlá lintera
  modules/                    monitoring, identity, registry, sql, servicebus, storage,
                              containerAppsEnvironment, containerApp, containerAppJob, staticWebApp
  static-web-app/             staticwebapp.config.json (SPA fallback, hlavičky)
scripts/
  bootstrap-azure.sh          jednorazové prepojenie Azure ↔ GitHub (OIDC)
  teardown-rg.sh              zmaže resource group po dátume v tagu expiresOn (volá teardown.yml)
  deploy-infra.sh             what-if / deploy Bicep (volá infra.yml)
  get-app-state.sh            aktuálne image + traffic pre Bicep
  release.sh                  deploy / stage / swap / cleanup / rollback revízií
  smoke-test.sh               čítacie smoke testy cez gateway
  wait-for-url.sh             čakanie na health endpoint
.github/
  workflows/                  ci, codeql, ai-review, infra, deploy, rollback
  actions/deploy-storefront/  composite action: config.json + upload do SWA
```
