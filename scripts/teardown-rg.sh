#!/usr/bin/env bash
# =============================================================================
# Zmaže resource group, ak už nastal dátum v jej tagu expiresOn (YYYY-MM-DD,
# počíta sa podľa času v Bratislave). Volá ho workflow teardown.yml.
#
# Použitie: scripts/teardown-rg.sh <resource-group> [--force] [--dry-run]
#   --force    zmaže bez ohľadu na expiresOn
#   --dry-run  len vypíše, čo by urobil
# Rovnako sa dajú zapnúť premennými prostredia FORCE=true a DRY_RUN=true (workflow).
#
# Do $GITHUB_OUTPUT zapíše gone=true, ak resource group neexistuje alebo Azure prijal
# jej zmazanie. RG bez tagu expiresOn je chyba (exit 1) - tag sa niekde stratil
# a bez neho by sa prostredie nikdy nezmazalo.
# =============================================================================
set -euo pipefail

RG="${1:?Chýba názov resource group}"
shift
[[ "${FORCE:-}" == true ]] && FORCE=true || FORCE=false
[[ "${DRY_RUN:-}" == true ]] && DRY_RUN=true || DRY_RUN=false
for arg in "$@"; do
  case "$arg" in
    --force) FORCE=true ;;
    --dry-run) DRY_RUN=true ;;
    *) echo "Neznámy parameter: $arg" >&2; exit 1 ;;
  esac
done
POLL_SECONDS="${POLL_SECONDS:-15}"
POLL_TIMES="${POLL_TIMES:-120}"

output() { [[ -n "${GITHUB_OUTPUT:-}" ]] && echo "$1" >>"$GITHUB_OUTPUT"; return 0; }
summary() { echo "$1"; [[ -n "${GITHUB_STEP_SUMMARY:-}" ]] && echo "$1" >>"$GITHUB_STEP_SUMMARY"; return 0; }

# -o tsv explicitne: workflow má AZURE_CORE_OUTPUT=none a bez neho by az nevypísal nič.
exists="$(az group exists -n "$RG" -o tsv)" || exists="chyba az"
case "$exists" in
  true) ;;
  false)
    summary "✅ $RG neexistuje, nie je čo mazať"
    output "gone=true"
    exit 0
    ;;
  *)
    summary "❌ Nepodarilo sa zistiť, či $RG existuje (az vrátil '$exists')"
    exit 1
    ;;
esac

expires="$(az group show -n "$RG" --query "tags.expiresOn" -o tsv)"
today="$(TZ=Europe/Bratislava date +%F)"

if [[ "$FORCE" != true ]]; then
  if [[ -z "$expires" ]]; then
    summary "❌ $RG nemá tag expiresOn - doplň ho (az group update -n $RG --set tags.expiresOn=YYYY-MM-DD) alebo spusti teardown s force"
    output "gone=false"
    exit 1
  fi
  if [[ "$today" < "$expires" ]]; then
    summary "⏳ $RG sa zmaže $expires (dnes je $today)"
    output "gone=false"
    exit 0
  fi
fi

if [[ "$DRY_RUN" == true ]]; then
  summary "🧪 $RG by sa teraz zmazala (expiresOn: ${expires:-žiadny}, force: $FORCE)"
  output "gone=false"
  exit 0
fi

echo "Mažem $RG (expiresOn: ${expires:-žiadny}, force: $FORCE)…"
az group delete -n "$RG" --yes --no-wait
output "gone=true"

# Identita, ktorou sme prihlásení, je v mazanej RG - počas mazania môže prestať fungovať,
# preto chyby pri čakaní ignorujeme. Zmazanie je už prijaté.
for _ in $(seq "$POLL_TIMES"); do
  exists="$(az group exists -n "$RG" -o tsv 2>/dev/null || echo unknown)"
  if [[ "$exists" == "false" ]]; then
    summary "🗑️ $RG zmazaná"
    exit 0
  fi
  if [[ "$exists" != "true" ]]; then
    summary "🗑️ $RG sa maže (identita už neexistuje, Azure to dokončí sám)"
    exit 0
  fi
  sleep "$POLL_SECONDS"
done
summary "🗑️ $RG sa ešte maže, Azure to dokončí sám"
