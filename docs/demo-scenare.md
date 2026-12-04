# Scenáre na prednášku

Demo sa nespúšťa naživo. Všetko nižšie sa pripraví vopred a na prednáške sa ukazujú hotové behy pipeline, PR a Azure portál.

## 0. Príprava (raz)

1. Repo na GitHub (private stačí): `gh repo create <owner>/zrnko --private --source . --push` (najprv prvý commit na `main`).
2. Azure: `az login`, `gh auth login`, potom
   `scripts/bootstrap-azure.sh --subscription <id> --repo <owner>/zrnko --approver-self`
3. Voliteľné secrets: `ANTHROPIC_API_KEY` (AI review), `CHAOS_KEY`.
4. Actions: **Infra** (test, potom prod) → **Deploy** → ešte raz **Infra** (zapne health probes).
5. Branch protection na `main` s povinnými CI checkmi.

Detaily, ceny a teardown: `docs/deploy.md`. Po prednáške: `az group delete -n rg-zrnko-test` a `az group delete -n rg-zrnko-prod`.

## 1. Agent píše kód (sekcia „agent“)

Ukázať v repe: `CLAUDE.md` (ústava), `.claude/skills` (postupy), `.claude/agents/reviewer.md` (subagent), `.claude/hooks` (mantinely).

Nahrávka/screenshot: požiadať Claude Code „Pridaj do loyalty endpoint s históriou bodov“. Ukázať, že:
- načíta skill `new-endpoint`,
- hook `guard.mjs` zablokuje `git push origin main` (slovenská hláška),
- Stop hook `done-gate.mjs` ho nepustí skončiť, kým nie sú zelené testy.

## 2. PR, ktorý CI zastaví (sekcia „pull request“)

Branch `demo/zlate-zrnko-skor` s jednou „nevinnou“ zmenou v `src/Zrnko.Loyalty.Api/Domain/LoyaltyRules.cs`:

```csharp
public const int GoldThreshold = 450; // marketing chcel Zlaté zrnko skôr
```

Bez úpravy testov. CI spadne na `Assigns_tier_by_points(499, "Strieborné zrnko")` - test chráni obchodné pravidlo z kontraktu. AI reviewer sa k tomu vyjadrí v komentári. Potom druhý commit, ktorý upraví kontrakt + testy, a PR je zelený.

Na prednáške: červený beh, komentár AI reviewera, zelený beh.

## 3. Test, staging, swap (sekcia „test / staging“)

Merge do `main` spustí **Deploy**:
1. build obrazov raz → nasadenie na **test** → smoke testy,
2. schválenie v GitHub environment `production`,
3. nová revízia v prod s labelom `staging` na 0 % traffic → smoke testy proti staging URL,
4. **swap**: 100 % na novú revíziu, stará ostáva ako `previous` pre okamžitý rollback (workflow **Rollback**).

Na prednáške: beh Deploy s čakaním na schválenie, Revisions v Azure portáli (dve revízie, traffic split).

## 4. Monitoring a chaos (sekcia „produkcia“)

Appky škálujú na nulu a job `traffic` sa spúšťa len ručne. Pred ukážkou spusti simuláciu nákupov na
`/ops/traffic` (alebo `az containerapp job start -n caj-zrnko-traffic-prod -g rg-zrnko-prod`), aby
Application Insights mal dáta a appky boli zahriate.

Chaos (spomalenie a chyby skladu) zapni počas bežiacej simulácie. Nastavenie je len v pamäti
repliky warehouse: keď sa sklad po ~5 minútach nečinnosti uspí, chaos sa vypne.

```bash
GW=https://<gateway-fqdn>
KEY=$(az containerapp secret show -g rg-zrnko-prod -n ca-zrnko-warehouse-prod --secret-name chaos-key --query value -o tsv)
curl -X PUT "$GW/api/warehouse/chaos" -H "X-Chaos-Key: $KEY" -H 'Content-Type: application/json' \
  -d '{"failureRate":0.5,"latencyMs":800}'
```

alebo cez skrytú stránku storefrontu `/ops`. Vypnúť: rovnaký PUT s `0` a `0`.

V App Insights ukázať: **Application Map** (gateway → orders → warehouse s červenou), **Failures**, **end-to-end transaction** jednej objednávky (HTTP + Service Bus + loyalty + invoicing v jednom trace).

Poznámka: retry v `orders` veľa chýb skladu „prežije“ - objednávky prejdú, len pomalšie. To je pekná pointa o resilience.
