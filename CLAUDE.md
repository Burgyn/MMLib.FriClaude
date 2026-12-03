# Zrnko

Demo e-shop s kávou a čajom pre prednášku na FRI UNIZA. Mikroslužby v .NET 10 + Aspire 13, storefront v Angulare 21, nasadenie do Azure Container Apps cez GitHub Actions a Bicep.

**Zdroj pravdy pre API a udalosti je `docs/demo-contract.md`.** Meníš endpoint alebo udalosť? Najprv kontrakt, potom kód.

## Príkazy

```bash
dotnet build Zrnko.slnx                              # warnings = errors
dotnet test --solution Zrnko.slnx                    # unit testy (xUnit v3, Microsoft.Testing.Platform)
dotnet run --project src/Zrnko.AppHost               # celá appka lokálne (Docker musí bežať)
teapie test tests/teapie --no-cache-vars             # API testy proti bežiacej appke
cd tests/e2e && npx playwright test                  # E2E proti bežiacej appke
cd src/storefront && npm run lint && npm test        # frontend
```

Lokálne adresy: dashboard http://localhost:15100, gateway http://localhost:5100, storefront http://localhost:4200.

## Architektúra

- `src/Zrnko.Gateway` - YARP, jediný vstup zvonku. Routy `/api/<služba>/**`.
- `catalog`, `orders`, `warehouse`, `loyalty`, `invoicing` - každá služba má **vlastnú databázu**. Nikdy nečítaj DB inej služby.
- `orders` volá `catalog` a `warehouse` synchrónne (HTTP), potom publikuje `OrderPlaced`.
- `loyalty`, `invoicing`, `notifications` reagujú na udalosti z Azure Service Bus (topics `orders`, `invoices`). Názvy sú konštanty v `Zrnko.Contracts`.
- `Zrnko.Jobs` - `traffic` (simulácia nákupov) a `daily-report` (CSV do blobu).
- `Zrnko.ServiceDefaults` - telemetria, health (`/health`, `/alive`), resilience, event bus. Toto pridávaj sem, nie do služieb.

## Pravidlá

- **Vertikálne slices**: všetko k endpointu v `Features/<Akcia>/` alebo `Features/<Oblasť>/<Akcia>.cs`. Žiadne Services/Repositories vrstvy.
- Volania iných služieb len cez typed `HttpClient` s `https+http://<služba>` (service discovery), nikdy natvrdo URL.
- Event handlery sú **idempotentné** (uložený `EventId`, duplikát sa preskočí). Service Bus doručuje „aspoň raz“.
- Nová konfigurácia = rovnaký kľúč v `src/Zrnko.AppHost/Program.cs` aj v `infra/main.bicep`. Inak to lokálne funguje a v Azure nie.
- Nový topic/subscription = AppHost + Bicep + kontrakt (tri miesta).
- Zmena DB = EF migrácia (`dotnet ef migrations add <Názov> --project src/Zrnko.<Služba>`), migrácie sa spúšťajú pri štarte.
- Každá zmena správania má test: unit test v `tests/Zrnko.<Služba>.Tests`, pri zmene API aj TeaPie scenár.
- Neloguj osobné údaje (e-mail, adresa) v plnom znení.
- Texty pre používateľa sú po slovensky, kód a identifikátory po anglicky.

## Git

- Nikdy nepushuj do `main`, nepoužívaj `--no-verify`, force push ani `git add -A`. Hooky v `.claude/hooks` to aj tak zablokujú.
- Pred PR spusti subagenta `reviewer`.

## Kde čo nájdeš

- Postupy: skills `new-endpoint`, `new-event-handler`, `teapie-test` v `.claude/skills`.
- Nasadenie, prostredia, staging swap a rollback: `docs/deploy.md`.
