---
name: new-endpoint
description: Use when adding or changing an HTTP endpoint in a Zrnko service (catalog, orders, warehouse, loyalty, invoicing) - new route, new request/response, new query or command. Covers the vertical slice, gateway route, contract doc, unit test and TeaPie test.
---

# Nový endpoint v Zrnku

Endpoint je **vertikálny rez**: všetko, čo k nemu patrí, žije v jednom priečinku `Features/<Oblasť>/` danej služby. Neopakuj vzor, ktorý vidíš okolo, ak je v rozpore s týmto návodom.

## Postup

1. **Kontrakt najprv.** Doplň endpoint do `docs/demo-contract.md` (cesta, request, response, chybové stavy). Ak ho volá frontend, kontrakt je pre neho zdroj pravdy.
2. **Slice.** V službe vytvor `Features/<Akcia>/` (väčší slice, napr. `Orders.Api/Features/PlaceOrder/` s Endpoint/Handler/Request/Result) alebo `Features/<Oblasť>/<Akcia>.cs` (malý slice, napr. `Loyalty.Api/Features/Accounts/GetAccount.cs`):
   - `record` pre request a response (camelCase JSON je default),
   - extension `Map<Akcia>(this RouteGroupBuilder group)` s `MapGet/MapPost`, `WithName`, `Produces`, ktorá vracia `group` (reťazí sa),
   - handler ako lambda alebo statická metóda, závislosti cez parametre (DbContext, HttpClient, ...).
   - Validácia na hranici: zlý vstup = `Results.ValidationProblem`, nenájdené = `404`, konflikt = `409`.
3. **Registrácia.** Pridaj `.Map<Akcia>()` do `app.MapGroup("/api/<služba>")` v `Program.cs`.
4. **Gateway.** Ak má byť endpoint dostupný zvonku, over, že ho YARP route v `Zrnko.Gateway` pokrýva (`/api/<služba>/**`).
5. **Unit test** do `tests/Zrnko.<Služba>.Tests` na doménovú logiku (nie na framework).
6. **TeaPie test** do `tests/teapie/` - šťastná cesta + jeden chybový stav. Použi skill `teapie-test`.
7. Over: `dotnet build`, `dotnet test`, a ak beží Aspire, `teapie test tests/teapie`.

## Čo nerobiť

- Nečítaj databázu inej služby. Potrebuješ dáta inej služby? HTTP volanie cez typed `HttpClient` s `BaseAddress = new Uri("https+http://<služba>")` alebo udalosť zo `Zrnko.Contracts`.
- Nepridávaj Application/Services/Repositories vrstvy - slice to nepotrebuje.
- Neloguj osobné údaje (e-mail, adresu) v plnom znení.
