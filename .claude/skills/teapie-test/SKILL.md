---
name: teapie-test
description: Use when writing or fixing TeaPie API tests in tests/teapie for Zrnko - new endpoint coverage, a regression test for a bug, or waiting for an asynchronous effect (loyalty points, invoice) after an order.
---

# TeaPie testy

TeaPie testy volajú **reálne bežiacu aplikáciu cez gateway** (lokálne Aspire na `http://localhost:5100`, v CI rovnako). Overujú kontrakt z `docs/demo-contract.md`, nie implementáciu.

## Pravidlá

- Jeden scenár = `NNN-<správanie>-req.http` (+ voliteľne `-init.csx` a `-test.csx`) v priečinku oblasti, napr. `tests/teapie/002-objednavky/003-objednavka-mimo-skladu-req.http`. Pomenúva sa podľa správania, nie podľa endpointu.
- Každý request má mená a testy na status kód aj na kľúčové polia odpovede.
- Dáta si test vytvára sám (unikátny e-mail na beh), nespolieha sa na poradie iných testov.
- Asynchrónne efekty (body, faktúra) over s opakovaním a timeoutom - nie `sleep`.
- Hodnoty prostredia (base URL, chaos kľúč) len z `tests/teapie/.teapie/env.json` (alebo env premennej `ZRNKO_GATEWAY_URL`), nikdy natvrdo.

## Spustenie

```bash
teapie test tests/teapie --no-cache-vars
```

Pred tým musí bežať aplikácia: `dotnet run --project src/Zrnko.AppHost`.

Ak test padá: najprv over kontrakt a či aplikácia beží (`curl localhost:5100/health`), až potom meň test. Test, ktorý opravíš tak, aby prešiel, ale netestuje pôvodné správanie, je horší než žiadny.
