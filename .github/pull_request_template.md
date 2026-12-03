## Čo a prečo

<!-- Jednou-dvoma vetami: čo sa mení a aký problém to rieši. Odkaz na issue, ak existuje. -->

## Typ zmeny

- [ ] ✨ Nová funkcionalita
- [ ] 🐛 Oprava chyby
- [ ] ♻️ Refaktoring (bez zmeny správania)
- [ ] 🏗️ Infra / CI/CD
- [ ] 📝 Dokumentácia

## Dotknuté služby

- [ ] gateway
- [ ] catalog
- [ ] orders
- [ ] warehouse
- [ ] loyalty
- [ ] invoicing
- [ ] notifications
- [ ] jobs
- [ ] storefront
- [ ] infra (`infra/`, `.github/`)

## Ako to bolo otestované

- [ ] Unit testy (`dotnet test` / `npm test`)
- [ ] API testy (TeaPie)
- [ ] E2E (Playwright)
- [ ] Lokálne cez Aspire (`dotnet run --project src/Zrnko.AppHost`)

## Checklist

- [ ] Dodržaný kontrakt v `docs/demo-contract.md` (alebo je zmena kontraktu popísaná vyššie)
- [ ] Žiadne tajomstvá ani connection stringy v kóde
- [ ] Nové env premenné / Azure zdroje sú doplnené v `infra/`
- [ ] Ak sa mení API alebo udalosti, sú upravené aj testy a dokumentácia

## Screenshot / poznámky pre reviewera

<!-- Voliteľné -->
