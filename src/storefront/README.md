# Zrnko storefront

Angular 21 (standalone, signals, zoneless) e-shop for the Zrnko demo. API contract: `docs/demo-contract.md`.

| Command | What it does |
|---|---|
| `npm start` | `ng serve` with `/api` proxied to the gateway |
| `npm run start:aspire` | same, port from `PORT` (default 4200); used by Aspire |
| `npm run build` | production build into `dist/storefront/browser` (Azure Static Web Apps) |
| `npm test` | unit tests (Vitest), single run |
| `npm run lint` | angular-eslint |

Proxy target (`proxy.conf.mjs`): `GATEWAY_URL` → `services__gateway__http__0` → `http://localhost:5100`.

Runtime config: `/config.json` → `{ "apiBaseUrl": "" }`. Empty = same origin (dev proxy); in Azure set the gateway URL.
`public/staticwebapp.config.json` provides SPA navigation fallback.

`/ops` (not in navigation) reads and sets warehouse chaos (`latencyMs`, `failureRate`) with an `X-Chaos-Key`.
