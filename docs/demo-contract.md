# Zrnko — demo eshop pre prednášku na FRI

Demo pre prednášku „Agenti napísali kód. Čo s ním ďalej?“ (FRI UNIZA, 1. ročník Ing., predmet C#/.NET).
Prednáška je o týždeň. Demo sa **neukazuje naživo**: prednášajúci ukáže hotovú appku, hotové behy GitHub Actions
a zdroje v Azure portáli. Musí to preto vyzerať reálne a dôveryhodne, mať veľa služieb na Application Map
a byť pekné (žiadny „AI slop“ dizajn).

**Zrnko** = eshop s výberovou kávou (zrnková káva, čaje, pomôcky). UI je po slovensky.

Tento dokument je **kontrakt** medzi časťami (backend, frontend, infra). Ak ho meníš, drž sa ho alebo zmenu jasne nahlás.

## Technológie

- .NET 10 (SDK 10.0.404), C# 14, minimal APIs, EF Core 10 + SQL Server, **Aspire 13** (`Aspire.AppHost.Sdk`, nie staré workloady).
- Angular 21 (standalone, signals, nový control flow), SCSS. Žiadne veľké UI knižnice — vlastný dizajn.
- Messaging: Azure Service Bus (lokálne emulátor cez Aspire `RunAsEmulator()`).
- Blob: Azure Storage (lokálne Azurite cez Aspire `RunAsEmulator()`).
- Telemetria: OpenTelemetry cez ServiceDefaults → Azure Monitor (`Azure.Monitor.OpenTelemetry.AspNetCore`, zapne sa, keď existuje `APPLICATIONINSIGHTS_CONNECTION_STRING`).
- Testy: xUnit v3 (unit), TeaPie (API testy, `.http` súbory, tool je nainštalovaný: `teapie`), Playwright (e2e, TypeScript).

## Štruktúra repa

```
Zrnko.slnx                       (alebo .sln)
src/
  Zrnko.AppHost/                 Aspire orchestrácia
  Zrnko.ServiceDefaults/         OTel, health checks, service discovery, resilience
  Zrnko.Contracts/               zdieľané udalosti (records) + názvy topicov
  Zrnko.Gateway/                 YARP reverse proxy, jediný vstup pre frontend
  Zrnko.Catalog.Api/
  Zrnko.Orders.Api/
  Zrnko.Warehouse.Api/
  Zrnko.Loyalty.Api/
  Zrnko.Invoicing.Api/
  Zrnko.Notifications.Worker/    BackgroundService, bez HTTP API (len /health)
  Zrnko.Jobs/                    konzolová appka, režimy: traffic | daily-report
  storefront/                    Angular app
tests/
  Zrnko.*.Tests/                 xUnit unit testy
  teapie/                        TeaPie API testy
  e2e/                           Playwright
infra/                           Bicep
.github/workflows/
scripts/                         bootstrap Azure, pomocné skripty
.claude/                         CLAUDE.md nastavenia, skills, hooks, agent (ukážka pre prednášku)
```

## Služby (Aspire resource name = Container App name suffix)

| Resource | Projekt | Úloha | DB |
|---|---|---|---|
| `gateway` | Zrnko.Gateway | YARP, routuje `/api/catalog/**` → catalog, `/api/orders/**` → orders, `/api/loyalty/**` → loyalty, `/api/invoices/**` → invoicing, `/api/warehouse/**` → warehouse. CORS pre storefront. | – |
| `catalog` | Zrnko.Catalog.Api | produkty, kategórie, URL fotiek (blob) | `catalogdb` |
| `orders` | Zrnko.Orders.Api | checkout; **sync** HTTP volá `catalog` (ceny) a `warehouse` (rezervácia), potom publikuje `OrderPlaced` | `ordersdb` |
| `warehouse` | Zrnko.Warehouse.Api | sklad, rezervácie; má **chaos prepínač** | `warehousedb` |
| `loyalty` | Zrnko.Loyalty.Api | odoberá `OrderPlaced` → body (1 bod za každé celé 1 €) | `loyaltydb` |
| `invoicing` | Zrnko.Invoicing.Api | odoberá `OrderPlaced` → faktúra + PDF do blobu `invoices`, publikuje `InvoiceIssued` | `invoicingdb` |
| `notifications` | Zrnko.Notifications.Worker | odoberá `OrderPlaced`, `InvoiceIssued` → „odošle e-mail“ (uloží do tabuľky + log) | `notificationsdb` |
| `jobs` | Zrnko.Jobs | `traffic` = simuluje nakupujúcich cez gateway; `daily-report` = CSV tržieb do blobu `reports` | – |
| `storefront` | src/storefront | Angular | – |

Infra resources v Aspire: `sql` (SQL Server, jedna inštancia, databázy vyššie), `messaging` (Service Bus), `storage` → bloby `blobs` (kontajnery `products`, `invoices`, `reports`).

### Service Bus

- Topic `orders`: správa `OrderPlaced`; subscriptions `loyalty`, `invoicing`, `notifications`.
- Topic `invoices`: správa `InvoiceIssued`; subscription `notifications`.
- Telo správy = JSON (System.Text.Json, camelCase), `Subject` = názov typu udalosti, `MessageId` = id udalosti.

### Udalosti (Zrnko.Contracts)

```csharp
public sealed record OrderPlaced(Guid EventId, Guid OrderId, string OrderNumber, string CustomerEmail, string CustomerName,
    IReadOnlyList<OrderLine> Lines, decimal Total, DateTimeOffset PlacedAt);
public sealed record OrderLine(Guid ProductId, string Sku, string Name, int Quantity, decimal UnitPrice);
public sealed record InvoiceIssued(Guid EventId, Guid InvoiceId, string InvoiceNumber, Guid OrderId, string OrderNumber,
    string CustomerEmail, decimal Total, string PdfUrl, DateTimeOffset IssuedAt);
```

## HTTP API (cez gateway, prefix `/api`)

Všetko JSON, camelCase, ceny v EUR ako number. Chyby ako ProblemDetails.

**Catalog**
- `GET /api/catalog/categories` → `[{ id, slug, name, description }]`
- `GET /api/catalog/products?category={slug}&search={q}` → `[{ id, sku, slug, name, shortDescription, price, categorySlug, imageUrl, origin, roastLevel, tastingNotes: string[], weightGrams, inStock: bool }]`
  - `inStock` catalog nezisťuje sám synchronne pri každom produkte — môže volať warehouse `GET /api/warehouse/stock` raz (batch) a výsledok spojiť. (To je ďalšia hrana na mape.)
- `GET /api/catalog/products/{slug}` → produkt + `description` (dlhší text)

**Orders**
- `POST /api/orders` body `{ customerEmail, customerName, address: { street, city, zip }, lines: [{ productId, quantity }] }`
  → `201 { id, orderNumber, status, total, lines:[...], placedAt }`
  - `409` ak nie je na sklade (warehouse rezervácia zlyhala), `503` ak warehouse neodpovedá (po resilience).
- `GET /api/orders/{id}` → objednávka vrátane `status` (`Placed`) a `invoiceNumber`/`invoiceUrl` ak už existuje (orders ich získa z invoicing `GET /api/invoices/by-order/{orderId}`).
- `GET /api/orders?email=` → zoznam objednávok zákazníka.

**Warehouse**
- `GET /api/warehouse/stock` → `[{ productId, sku, available }]`
- `POST /api/warehouse/reservations` body `{ orderId, lines:[{ productId, quantity }] }` → `200` / `409`
- `GET /api/warehouse/chaos` → `{ latencyMs, failureRate }`; `PUT /api/warehouse/chaos` body rovnaký. (V reálnom svete by bolo za autentifikáciou; tu chránené hlavičkou `X-Chaos-Key`, hodnota z konfigurácie `Chaos:Key`, lokálne `local-chaos`.)

**Loyalty**
- `GET /api/loyalty/{email}` → `{ email, points, tier: "Zrnko" | "Strieborné zrnko" | "Zlaté zrnko", history: [{ orderNumber, points, at }] }`
  - tier: <100 Zrnko, <500 Strieborné, inak Zlaté.

**Invoicing**
- `GET /api/invoices/by-order/{orderId}` → `{ id, invoiceNumber, total, pdfUrl, issuedAt }` alebo 404
- `GET /api/invoices/{id}/pdf` → PDF stream (z blobu). `pdfUrl` ukazuje na túto URL cez gateway.

Každá služba: `/health` a `/alive` (ServiceDefaults), OpenAPI v Development.

## Seed dáta

Catalog seeduje ~16 produktov v 4 kategóriách (`zrnkova-kava`, `filtrovana`, `caj`, `pomocky`), slovenské názvy a reálne pôsobiace popisy (pôvod, praženie, chuťové tóny). Product id sú **pevné GUIDy** zdieľané s warehouse seedom (napr. v `Zrnko.Contracts/SeedProducts.cs`), aby sklad sedel s katalógom.
Fotky produktov: catalog pri štarte nahrá do blobu `products` obrázky z `src/Zrnko.Catalog.Api/SeedImages/` (ak tam ešte nie sú) a `imageUrl` je verejná blob URL. Obrázky sú vlastné štylizované SVG ilustrácie (žiadne sťahovanie z internetu).

DB schémy: EF Core migrácie, aplikované pri štarte (`Database.MigrateAsync()`), pre demo v poriadku.

## Konfigurácia a nasadenie (kontrakt pre infra)

- Každá .NET služba je kontajner (`dotnet publish /t:PublishContainer` — bez Dockerfile), image name `zrnko-<resource>` (napr. `zrnko-catalog`), port **8080**.
- Connection strings / config cez env premenné v Aspire konvencii, aby fungovali rovnako lokálne aj v Azure:
  - SQL: `ConnectionStrings__catalogdb` atď. V Azure: `Server=tcp:<server>.database.windows.net;Database=catalogdb;Authentication=Active Directory Managed Identity;User Id=<uami-client-id>;Encrypt=True`
  - Service Bus: `ConnectionStrings__messaging` = v Azure `<namespace>.servicebus.windows.net` (fully qualified namespace) + `AZURE_CLIENT_ID` = client id user-assigned managed identity. Používaj Aspire klientske integrácie (`AddAzureServiceBusClient("messaging")`, `AddAzureBlobServiceClient("blobs")`, `AddSqlServerDbContext` / `AddSqlServerDbContext<T>("catalogdb")`), ktoré toto podporujú.
  - Blob: `ConnectionStrings__blobs` = v Azure `https://<account>.blob.core.windows.net/`.
  - Service discovery medzi službami: `services__catalog__http__0=https://<app>.internal...` — v Azure sa nastaví na interné FQDN Container Apps; lokálne Aspire. HttpClient volá `http://catalog` cez service discovery.
  - `APPLICATIONINSIGHTS_CONNECTION_STRING`, `OTEL_SERVICE_NAME=<resource>`.
  - `Chaos__Key` (warehouse).
- Azure: jedna user-assigned managed identity `id-zrnko-<env>` pre všetky appky; je Entra admin SQL servera (netreba T-SQL granty), má `Azure Service Bus Data Owner`, `Storage Blob Data Contributor`, `AcrPull`.
- Frontend: Azure Static Web App. Angular si pri štarte načíta `/config.json` `{ "apiBaseUrl": "https://<gateway-fqdn>" }`. Lokálne (Aspire) `apiBaseUrl` = `""` a dev server proxy-uje `/api` na gateway (proxy target z env `services__gateway__http__0` alebo `GATEWAY_URL`).
- Prostredia: `test` a `prod` (resource groups `rg-zrnko-test`, `rg-zrnko-prod`). Prod Container Apps v **multiple revision mode**: nová verzia sa nasadí ako revízia s labelom `staging` na 0 % trafficu (nad produkčnými dátami), prebehnú smoke testy na staging label URL, potom sa traffic prepne na 100 % a label sa presunie (= „swap“). Rollback = prepnúť späť na predchádzajúcu revíziu.
- Jobs: Container Apps Jobs — `traffic` (cron každých 5 min, ~60 s simulácie), `daily-report` (cron denne 05:00).
