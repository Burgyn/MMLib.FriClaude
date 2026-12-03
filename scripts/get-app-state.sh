#!/usr/bin/env bash
# Vypíše aktuálny stav nasadených Container Apps / Jobs prostredia ako JSON pre Bicep
# parameter `existingApps`:
#   { "gateway": { "image": "...", "traffic": [...] }, "job-traffic": { "image": "..." }, ... }
#
# Vďaka tomu infra deploy (infra.yml) neprepíše image nasadené pipeline-om a v prod
# nezmení rozdelenie trafficu medzi revíziami. Pri prvom nasadení vráti {}.
#
# Použitie: scripts/get-app-state.sh <test|prod>
set -euo pipefail

ENV_NAME="${1:?Použitie: $0 <test|prod>}"
RG="rg-zrnko-${ENV_NAME}"

apps_json="$(az containerapp list -g "$RG" -o json 2>/dev/null || echo '[]')"
jobs_json="$(az containerapp job list -g "$RG" -o json 2>/dev/null || echo '[]')"

jq -cn --argjson apps "$apps_json" --argjson jobs "$jobs_json" '
  ($apps
    | map(select(.tags["zrnko-service"] != null))
    | map({
        key: .tags["zrnko-service"],
        value: ({ image: .properties.template.containers[0].image }
          + (if .properties.configuration.ingress.traffic != null
             # Len pravidlá s trafficom a labely production/previous (staging/inaktívne revízie vynecháme).
             then { traffic: (.properties.configuration.ingress.traffic
                     | map(select(.weight > 0 or .label == "production" or .label == "previous"))
                     | map(with_entries(select(.value != null)))) }
             else {} end))
      })
    | from_entries)
  +
  ($jobs
    | map(select(.tags["zrnko-job"] != null))
    | map({ key: ("job-" + .tags["zrnko-job"]), value: { image: .properties.template.containers[0].image } })
    | from_entries)
'
