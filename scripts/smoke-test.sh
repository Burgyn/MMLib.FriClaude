#!/usr/bin/env bash
# Smoke testy nasadeného Zrnka cez gateway (a voliteľne storefront).
# Len čítacie požiadavky — bezpečné aj nad produkčnými dátami (staging revízia v prod).
#
# Použitie: scripts/smoke-test.sh <gateway-url> [storefront-url]
#   napr.   scripts/smoke-test.sh https://ca-zrnko-gateway-prod---staging.<domain>
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
# shellcheck source=lib/zrnko.sh
source "$SCRIPT_DIR/lib/zrnko.sh"

GATEWAY_URL="${1:?Použitie: $0 <gateway-url> [storefront-url]}"
GATEWAY_URL="${GATEWAY_URL%/}"
STOREFRONT_URL="${2:-}"
STOREFRONT_URL="${STOREFRONT_URL%/}"
WARMUP_TIMEOUT_SECONDS="${WARMUP_TIMEOUT_SECONDS:-300}"

failures=0
rows=()

# check <názov> <url> <jq filter, ktorý musí vrátiť true | ''> [očakávané HTTP kódy]
check() {
  local name="$1" url="$2" assertion="$3" expected="${4:-200}" body status started elapsed
  body="$(mktemp)"
  started=$(date +%s%3N 2>/dev/null || date +%s000)
  # Opakovanie pri timeoute: služby škálujú na nulu a prvý request ich štartuje.
  status="$(curl -sS -o "$body" -w '%{http_code}' --max-time 30 --retry 3 --retry-delay 5 --retry-all-errors "$url" || echo 000)"
  elapsed=$(($(date +%s%3N 2>/dev/null || date +%s000) - started))

  local result="✅"
  if [[ ! " $expected " =~ \ $status\  ]]; then
    result="❌ HTTP $status"
  elif [[ -n "$assertion" ]] && ! jq -e "$assertion" "$body" >/dev/null 2>&1; then
    result="❌ neplatná odpoveď"
  fi

  if [[ "$result" == "✅" ]]; then
    ok "$name ($status, ${elapsed} ms)"
  else
    warn "$name → $result"
    head -c 500 "$body" || true
    echo
    failures=$((failures + 1))
  fi
  rows+=("| $name | \`${url#https://}\` | $status | ${elapsed} ms | $result |")
  rm -f "$body"
}

log "Čakám, kým gateway odpovie na /health (max ${WARMUP_TIMEOUT_SECONDS}s)…"
"$SCRIPT_DIR/wait-for-url.sh" "$GATEWAY_URL/health" "$WARMUP_TIMEOUT_SECONDS"
# Gateway /health netestuje závislosti - prebudíme aj služby za ňou (škálujú na nulu).
for path in /api/catalog/categories /api/warehouse/stock "/api/orders?email=smoke-test%40zrnko.sk"; do
  "$SCRIPT_DIR/wait-for-url.sh" "$GATEWAY_URL$path" "$WARMUP_TIMEOUT_SECONDS"
done

check "Gateway health" "$GATEWAY_URL/health" ""
check "Kategórie" "$GATEWAY_URL/api/catalog/categories" 'type == "array" and length > 0'
check "Produkty" "$GATEWAY_URL/api/catalog/products" 'type == "array" and length > 0 and (.[0] | has("sku") and has("price"))'
check "Detail produktu" "$GATEWAY_URL/api/catalog/products/$(curl -sS --max-time 30 "$GATEWAY_URL/api/catalog/products" | jq -r '.[0].slug // "neexistuje"')" 'has("description")'
check "Sklad" "$GATEWAY_URL/api/warehouse/stock" 'type == "array"'
check "Vernostný program" "$GATEWAY_URL/api/loyalty/smoke-test%40zrnko.sk" '' "200 404"
check "Objednávky zákazníka" "$GATEWAY_URL/api/orders?email=smoke-test%40zrnko.sk" 'type == "array"'

if [[ -n "$STOREFRONT_URL" ]]; then
  check "Storefront" "$STOREFRONT_URL/" ""
  check "Storefront config.json" "$STOREFRONT_URL/config.json" 'has("apiBaseUrl")'
fi

summary "### 🔥 Smoke testy" "" "Gateway: $GATEWAY_URL" "" \
  "| Test | URL | HTTP | Čas | Výsledok |" "|---|---|---|---|---|" "${rows[@]}" ""

if ((failures > 0)); then
  summary "**❌ $failures test(ov) zlyhalo.**"
  fail "$failures smoke test(ov) zlyhalo"
fi
summary "**✅ Všetky smoke testy prešli.**"
ok "Všetky smoke testy prešli"
