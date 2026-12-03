---
name: new-event-handler
description: Use when a Zrnko service must react to something that happened in another service (order placed, invoice issued, ...) or publish a new integration event over Azure Service Bus. Covers contracts, topics/subscriptions in AppHost and Bicep, idempotent handler and tests.
---

# Reakcia na udalosť / nová udalosť

Služby sa o zmenách dozvedajú cez **udalosti na Service Bus**, nie cez priame volania. Tak môže napr. vernostný program vypadnúť bez toho, aby padla objednávka.

## Nová udalosť

1. `record` do `src/Zrnko.Contracts` - minulý čas (`OrderPlaced`, `InvoiceIssued`), vždy `EventId` (Guid) a čas udalosti.
2. Topic: ak ide o novú oblasť, nový topic. Pridaj ho na **troch** miestach, inak to lokálne funguje a v Azure nie:
   - `src/Zrnko.AppHost` (emulátor: `AddServiceBusTopic` + subscriptions),
   - `infra/` Bicep (topic + subscriptions),
   - `docs/demo-contract.md`.
3. Publikuj cez `IEventPublisher` až po uložení do DB (publisher nastaví `Subject` = názov typu, `MessageId` = `EventId`). Názvy topicov a subscriptions sú konštanty v `Zrnko.Contracts` (`Topics`, `Subscriptions`).

## Nový odberateľ

1. Subscription `<služba>` na topicu (AppHost + Bicep).
2. Handler v `Features/<Oblasť>/On<Udalosť>.cs` implementuje `IEventHandler<TUdalosť>` (`Zrnko.ServiceDefaults.Messaging`). Registrácia v `Program.cs`: `builder.AddEventBus().AddEventHandler<OrderPlaced, OnOrderPlaced>(Topics.Orders, Subscriptions.Loyalty);` Vzor: `src/Zrnko.Loyalty.Api/Features/Points/OnOrderPlaced.cs`.
3. **Idempotencia je povinná.** Service Bus doručuje „aspoň raz“ - rovnaká správa môže prísť dvakrát. Ulož si `EventId` a druhé spracovanie preskoč.
4. Chyba = správa sa vráti a skúsi znova; po vyčerpaní pokusov ide do dead-letter. Nezachytávaj výnimky len aby „nepadlo“.
5. Unit test handlera s fake dátami + test idempotencie (dve rovnaké správy = jeden efekt).
6. TeaPie: over efekt cez API s čakaním (retry), napr. body po objednávke.
