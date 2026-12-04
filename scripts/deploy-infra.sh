#!/usr/bin/env bash
# What-if / nasadenie infra/main.bicep do prostredia (volá .github/workflows/infra.yml).
#
#   scripts/deploy-infra.sh what-if <test|prod>
#   scripts/deploy-infra.sh deploy  <test|prod>
#
# Pred nasadením načíta aktuálne image a traffic Container Apps (scripts/get-app-state.sh),
# aby infra deploy neprepísal, čo nasadila release pipeline.
# Voliteľné env: ZRNKO_CHAOS_KEY (kľúč pre chaos endpoint warehouse).
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="$(cd "$SCRIPT_DIR/.." && pwd)"
# shellcheck source=lib/zrnko.sh
source "$SCRIPT_DIR/lib/zrnko.sh"

ACTION="${1:?Použitie: $0 <what-if|deploy> <test|prod>}"
ENV_NAME="${2:?Použitie: $0 <what-if|deploy> <test|prod>}"
RG="$(zrnko_rg "$ENV_NAME")"
TMP="${RUNNER_TEMP:-$(mktemp -d)}"

group_start "Aktuálny stav Container Apps v $RG"
ZRNKO_EXISTING_APPS="$("$SCRIPT_DIR/get-app-state.sh" "$ENV_NAME")"
export ZRNKO_EXISTING_APPS
jq . <<<"$ZRNKO_EXISTING_APPS"
group_end

common_args=(
  --resource-group "$RG"
  --template-file "$REPO_ROOT/infra/main.bicep"
  --parameters "$REPO_ROOT/infra/main.$ENV_NAME.bicepparam"
)

case "$ACTION" in
  what-if)
    az deployment group what-if "${common_args[@]}" \
      --result-format ResourceIdOnly --no-pretty-print -o json >"$TMP/whatif.json"

    summary "### 🔍 What-if · \`$ENV_NAME\`" "" "| Zmena | Zdroj |" "|---|---|"
    summary "$(jq -r '.changes[]
      | select(.changeType != "Ignore" and .changeType != "NoChange")
      | "| \(.changeType) | `\(.resourceId | split("/providers/")[1])` |"' "$TMP/whatif.json")"
    summary "" "Bez zmeny: $(jq '[.changes[] | select(.changeType == "NoChange")] | length' "$TMP/whatif.json") zdrojov" ""
    ok "What-if hotový"
    ;;

  deploy)
    az deployment group create "${common_args[@]}" \
      --name "zrnko-infra-${GITHUB_RUN_NUMBER:-local}-${GITHUB_RUN_ATTEMPT:-1}" \
      --query properties.outputs -o json >"$TMP/outputs.json"

    out() { jq -r --arg k "$1" '.[$k].value' "$TMP/outputs.json"; }
    set_output storefront_url "$(out storefrontUrl)"
    set_output gateway_url "$(out gatewayUrl)"

    summary "### ✅ Infra nasadená · \`$ENV_NAME\`" "" \
      "| Zdroj | Hodnota |" "|---|---|" \
      "| Resource group | \`$RG\` |" \
      "| Gateway | $(out gatewayUrl) |" \
      "| Storefront | $(out storefrontUrl) |" \
      "| Container Registry | \`$(out acrLoginServer)\` |" \
      "| SQL server | \`$(out sqlServerFqdn)\` |" \
      "| Service Bus | \`$(out serviceBusNamespace)\` |" \
      "| Redis | \`$(out redisHostName)\` |" \
      "| Application Insights | \`$(out appInsightsName)\` |" \
      "" "| Container App | FQDN |" "|---|---|"
    summary "$(jq -r '.containerApps.value[]
      | "| `\(.name)` | \(if .fqdn == "" then "– (bez ingressu)" else .fqdn end) |"' "$TMP/outputs.json")"
    ok "Infra $ENV_NAME nasadená"
    ;;

  *)
    fail "Neznáma akcia '$ACTION' (what-if | deploy)"
    ;;
esac
