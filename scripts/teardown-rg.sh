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
# Do $GITHUB_OUTPUT zapíše gone=true, ak resource group po behu neexistuje.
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

output() { [[ -n "${GITHUB_OUTPUT:-}" ]] && echo "$1" >>"$GITHUB_OUTPUT"; return 0; }
summary() { echo "$1"; [[ -n "${GITHUB_STEP_SUMMARY:-}" ]] && echo "$1" >>"$GITHUB_STEP_SUMMARY"; return 0; }

if [[ "$(az group exists -n "$RG")" != "true" ]]; then
  summary "✅ $RG neexistuje, nie je čo mazať"
  output "gone=true"
  exit 0
fi

expires="$(az group show -n "$RG" --query "tags.expiresOn" -o tsv)"
today="$(TZ=Europe/Bratislava date +%F)"

if [[ "$FORCE" != true ]]; then
  if [[ -z "$expires" ]]; then
    summary "⏸️ $RG nemá tag expiresOn, nechávam ju tak"
    output "gone=false"
    exit 0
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
az group delete -n "$RG" --yes
summary "🗑️ $RG zmazaná"
output "gone=true"
