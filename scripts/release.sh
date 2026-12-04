#!/usr/bin/env bash
# =============================================================================
# Release operácie nad Azure Container Apps pre Zrnko (volá deploy.yml a rollback.yml).
#
#   release.sh deploy        <env> <registry> <tag> <suffix>   # test: nová revízia = hneď live
#   release.sh stage         <env> <registry> <tag> <suffix>   # prod: nová revízia, label staging, 0 % traffic
#   release.sh swap          <env> <suffix>                    # prod: 100 % traffic na staging, labely production/previous
#   release.sh deploy-workers <env> <registry> <tag> <suffix>  # notifications + Container Apps Jobs
#   release.sh cleanup       <env>                             # prod: deaktivuje revízie okrem production/previous
#   release.sh rollback      <env> [suffix]                    # prod: traffic späť na `previous` (alebo danú revíziu)
#   release.sh wait-revision <rg> <app> <revision>             # počká, kým je revízia zdravá alebo nasadená so škálovaním na nulu
#
# Názov revízie: <app>--<suffix>, napr. ca-zrnko-catalog-prod--v42-1a2b3c4.
# Všetky príkazy sú idempotentné (re-run jobu nespadne na „revision already exists“).
# =============================================================================
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
# shellcheck source=lib/zrnko.sh
source "$SCRIPT_DIR/lib/zrnko.sh"

HEALTH_TIMEOUT_SECONDS="${HEALTH_TIMEOUT_SECONDS:-600}"

# --- helpers -----------------------------------------------------------------

revision_exists() { # <rg> <app> <revision>
  az containerapp revision show -g "$1" -n "$2" --revision "$3" --query name -o tsv >/dev/null 2>&1
}

revision_fqdn() { # <rg> <app> <revision>
  az containerapp revision show -g "$1" -n "$2" --revision "$3" --query properties.fqdn -o tsv
}

wait_for_revision() { # <rg> <app> <revision>
  local rg="$1" app="$2" rev="$3" waited=0 state health provisioning replicas
  while true; do
    # Jeden riadok oddelený '|': prázdna hodnota (null počas provisioningu) neposunie ostatné polia.
    # Pri chybe az zostanú polia prázdne a slučka čaká až do timeoutu.
    IFS='|' read -r state health provisioning replicas < <(az containerapp revision show -g "$rg" -n "$app" --revision "$rev" \
      --query "join('|', [properties.runningState || '', properties.healthState || '', properties.provisioningState || '', to_string(properties.replicas || \`0\`)])" \
      -o tsv) || true
    case "$health" in
      Healthy)
        ok "$rev je zdravá ($state)"
        return 0
        ;;
      Unhealthy)
        [[ "$state" == "Failed" ]] && fail "$rev zlyhala (runningState=$state)"
        ;;
    esac
    # Pri minReplicas 0 revízia bez requestu (alebo správy v Service Bus) nemá repliku,
    # takže zdravá nikdy nebude. Nasadená je - prvý request ju naštartuje.
    if [[ "$provisioning" == "Provisioned" && ("$state" == "ScaledToZero" || "${replicas:-0}" == "0") && "$state" != "Activating" ]]; then
      ok "$rev je nasadená a škáluje na nulu ($state)"
      return 0
    fi
    if ((waited >= HEALTH_TIMEOUT_SECONDS)); then
      az containerapp logs show -g "$rg" -n "$app" --revision "$rev" --tail 50 --type console 2>/dev/null || true
      fail "$rev nie je zdravá ani po ${HEALTH_TIMEOUT_SECONDS}s (runningState=$state, healthState=$health)"
    fi
    sleep 10
    waited=$((waited + 10))
  done
}

# Vytvorí novú revíziu s daným image (ak ešte neexistuje) a počká, kým je zdravá.
deploy_revision() { # <rg> <app> <image> <suffix> [ENV=VALUE ...]
  local rg="$1" app="$2" image="$3" suffix="$4"
  shift 4
  local rev
  rev="$(zrnko_revision "$app" "$suffix")"

  if revision_exists "$rg" "$app" "$rev"; then
    warn "$rev už existuje (re-run) — preskakujem vytvorenie"
    if [[ "$(az containerapp revision show -g "$rg" -n "$app" --revision "$rev" --query properties.active -o tsv)" != "true" ]]; then
      az containerapp revision activate -g "$rg" -n "$app" --revision "$rev" -o none
    fi
  else
    local args=(-g "$rg" -n "$app" --image "$image" --revision-suffix "$suffix" -o none)
    (($# > 0)) && args+=(--set-env-vars "$@")
    az containerapp update "${args[@]}"
  fi
  wait_for_revision "$rg" "$app" "$rev"
}

# V Multiple revision mode musí traffic smerovať na konkrétnu revíziu (nie „latest“),
# inak by nová revízia dostala 100 % hneď po vytvorení.
pin_traffic() { # <rg> <app>
  local rg="$1" app="$2" latest_weight latest_rev
  latest_weight="$(az containerapp ingress traffic show -g "$rg" -n "$app" \
    --query "[?latestRevision].weight | [0]" -o tsv)"
  if [[ -n "$latest_weight" && "$latest_weight" != "0" ]]; then
    latest_rev="$(az containerapp show -g "$rg" -n "$app" --query properties.latestRevisionName -o tsv)"
    log "Pripínam traffic $app na $latest_rev (namiesto 'latest')"
    az containerapp ingress traffic set -g "$rg" -n "$app" --revision-weight "latest=0" "$latest_rev=100" -o none
  fi
}

# Presunie 100 % trafficu na cieľovú revíziu a nastaví labely production/previous.
promote() { # <rg> <app> <target revision>
  local rg="$1" app="$2" target="$3" traffic current weights=()
  traffic="$(az containerapp ingress traffic show -g "$rg" -n "$app" -o json)"
  current="$(jq -r 'map(select(.weight > 0 and .revisionName != null)) | max_by(.weight) | .revisionName // empty' <<<"$traffic")"

  while IFS= read -r rev; do
    [[ -n "$rev" && "$rev" != "$target" ]] && weights+=("$rev=0")
  done < <(jq -r '.[] | select(.weight > 0 and .revisionName != null) | .revisionName' <<<"$traffic")
  if jq -e 'any(.[]; .latestRevision == true and .weight > 0)' <<<"$traffic" >/dev/null; then
    weights+=("latest=0")
  fi
  weights+=("$target=100")

  az containerapp ingress traffic set -g "$rg" -n "$app" --revision-weight "${weights[@]}" -o none

  if [[ -n "$current" && "$current" != "$target" ]]; then
    az containerapp revision label add -g "$rg" -n "$app" --revision "$current" --label previous --yes -o none
  fi
  az containerapp revision label add -g "$rg" -n "$app" --revision "$target" --label production --yes -o none
  ok "$app: 100 % → $target${current:+ (predtým $current, label 'previous')}"
}

env_domain() { # <env>
  az containerapp env show -g "$(zrnko_rg "$1")" -n "cae-zrnko-$1" --query properties.defaultDomain -o tsv
}

# --- commands ----------------------------------------------------------------

cmd_deploy() { # test: single revision mode — nová revízia nahradí starú, keď je zdravá
  local env="$1" registry="$2" tag="$3" suffix="$4" rg app
  rg="$(zrnko_rg "$env")"
  summary "### 🚀 Container Apps · \`$env\`" "" "| Služba | Revízia | Image |" "|---|---|---|"
  for svc in "${ZRNKO_HTTP_SERVICES[@]}"; do
    app="$(zrnko_app "$svc" "$env")"
    group_start "Deploy $svc → $(zrnko_revision "$app" "$suffix")"
    deploy_revision "$rg" "$app" "$registry/zrnko-$svc:$tag" "$suffix"
    group_end
    summary "| \`$svc\` | \`$(zrnko_revision "$app" "$suffix")\` | \`zrnko-$svc:${tag:0:7}\` |"
  done
  cmd_deploy_workers "$env" "$registry" "$tag" "$suffix"
}

cmd_stage() { # prod: nové revízie s labelom `staging` na 0 % trafficu
  local env="$1" registry="$2" tag="$3" suffix="$4" rg app rev domain
  rg="$(zrnko_rg "$env")"
  domain="$(env_domain "$env")"
  declare -A staged_fqdn=()

  summary "### 🧪 Staging revízie · \`$env\` (0 % trafficu)" "" "| Služba | Revízia | Staging URL |" "|---|---|---|"
  for svc in "${ZRNKO_HTTP_SERVICES[@]}"; do
    app="$(zrnko_app "$svc" "$env")"
    rev="$(zrnko_revision "$app" "$suffix")"
    group_start "Stage $svc → $rev"
    pin_traffic "$rg" "$app"

    # Staging revízia volá staging revízie svojich závislostí (revision FQDN je stabilná
    # aj po swape), takže smoke test cez staging gateway overí celý nový release.
    local overrides=()
    for dep in $(zrnko_dependencies "$svc"); do
      [[ -n "${staged_fqdn[$dep]:-}" ]] || fail "Závislosť $dep pre $svc ešte nie je nasadená"
      overrides+=("services__${dep}__http__0=https://${staged_fqdn[$dep]}" "services__${dep}__https__0=https://${staged_fqdn[$dep]}")
    done

    deploy_revision "$rg" "$app" "$registry/zrnko-$svc:$tag" "$suffix" "${overrides[@]}"
    az containerapp revision label add -g "$rg" -n "$app" --revision "$rev" --label staging --yes -o none
    staged_fqdn[$svc]="$(revision_fqdn "$rg" "$app" "$rev")"
    group_end

    local label_host="${app}---staging.${domain}"
    [[ "$svc" != "gateway" ]] && label_host="${app}---staging.internal.${domain}"
    summary "| \`$svc\` | \`$rev\` | \`https://$label_host\` |"
  done

  local staging_url
  staging_url="https://$(zrnko_app gateway "$env")---staging.${domain}"
  set_output staging_url "$staging_url"
  summary "" "**Staging gateway:** $staging_url"
}

cmd_swap() { # prod: staging → production
  local env="$1" suffix="$2" rg app rev
  rg="$(zrnko_rg "$env")"
  summary "### 🔁 Swap: staging → production" "" "| Služba | Production (100 %) | Previous (rollback) |" "|---|---|---|"
  # Gateway ako posledná — backendy sú pripravené skôr, než na ne príde nový traffic.
  for svc in "${ZRNKO_HTTP_SERVICES[@]}"; do
    app="$(zrnko_app "$svc" "$env")"
    rev="$(zrnko_revision "$app" "$suffix")"
    revision_exists "$rg" "$app" "$rev" || fail "$rev neexistuje — najprv spusti 'stage'"
    group_start "Swap $svc → $rev"
    promote "$rg" "$app" "$rev"
    local previous
    previous="$(az containerapp ingress traffic show -g "$rg" -n "$app" --query "[?label=='previous'].revisionName | [0]" -o tsv)"
    group_end
    summary "| \`$svc\` | \`$rev\` | \`${previous:-–}\` |"
  done
}

cmd_deploy_workers() { # notifications (bez ingressu) + Container Apps Jobs
  local env="$1" registry="$2" tag="$3" suffix="$4" rg app job
  rg="$(zrnko_rg "$env")"
  for svc in "${ZRNKO_WORKER_SERVICES[@]}"; do
    app="$(zrnko_app "$svc" "$env")"
    group_start "Deploy $svc → $(zrnko_revision "$app" "$suffix")"
    deploy_revision "$rg" "$app" "$registry/zrnko-$svc:$tag" "$suffix"
    group_end
    summary "| \`$svc\` | \`$(zrnko_revision "$app" "$suffix")\` | \`zrnko-$svc:${tag:0:7}\` |"
  done
  for name in "${ZRNKO_JOBS[@]}"; do
    job="$(zrnko_job "$name" "$env")"
    group_start "Deploy job $job"
    az containerapp job update -g "$rg" -n "$job" --image "$registry/zrnko-jobs:$tag" -o none
    ok "$job → zrnko-jobs:${tag:0:7}"
    group_end
    summary "| \`job/$name\` | cron | \`zrnko-jobs:${tag:0:7}\` |"
  done
}

cmd_cleanup() { # deaktivuje staré revízie (neplatíme za ne), production + previous ostávajú
  local env="$1" rg app keep
  rg="$(zrnko_rg "$env")"
  for svc in "${ZRNKO_HTTP_SERVICES[@]}"; do
    app="$(zrnko_app "$svc" "$env")"
    keep="$(az containerapp ingress traffic show -g "$rg" -n "$app" \
      --query "[?weight > \`0\` || label=='production' || label=='previous'].revisionName" -o tsv)"
    while IFS= read -r rev; do
      [[ -z "$rev" ]] && continue
      if ! grep -qx "$rev" <<<"$keep"; then
        log "Deaktivujem $rev"
        az containerapp revision deactivate -g "$rg" -n "$app" --revision "$rev" -o none
      fi
    done < <(az containerapp revision list -g "$rg" -n "$app" --query "[?properties.active].name" -o tsv)
  done
  ok "Aktívne ostali len production a previous revízie"
}

cmd_rollback() { # prod: traffic späť na `previous` (alebo na revíziu s daným suffixom)
  local env="$1" suffix="${2:-}" rg app target
  rg="$(zrnko_rg "$env")"
  local gateway_app target_image
  gateway_app="$(zrnko_app gateway "$env")"

  summary "### ⏪ Rollback · \`$env\`" "" "| Služba | Teraz production | Predtým |" "|---|---|---|"
  for svc in "${ZRNKO_HTTP_SERVICES[@]}"; do
    app="$(zrnko_app "$svc" "$env")"
    if [[ -n "$suffix" ]]; then
      target="$(zrnko_revision "$app" "$suffix")"
    else
      target="$(az containerapp ingress traffic show -g "$rg" -n "$app" --query "[?label=='previous'].revisionName | [0]" -o tsv)"
    fi
    [[ -n "$target" ]] || fail "$app nemá revíziu s labelom 'previous' — zadaj suffix revízie"
    revision_exists "$rg" "$app" "$target" || fail "$target neexistuje"

    group_start "Rollback $svc → $target"
    if [[ "$(az containerapp revision show -g "$rg" -n "$app" --revision "$target" --query properties.active -o tsv)" != "true" ]]; then
      log "Aktivujem $target"
      az containerapp revision activate -g "$rg" -n "$app" --revision "$target" -o none
    fi
    wait_for_revision "$rg" "$app" "$target"
    local before
    before="$(az containerapp ingress traffic show -g "$rg" -n "$app" --query "[?label=='production'].revisionName | [0]" -o tsv)"
    promote "$rg" "$app" "$target"
    group_end
    summary "| \`$svc\` | \`$target\` | \`${before:-–}\` |"
    [[ "$svc" == "gateway" ]] && target_image="$(az containerapp revision show -g "$rg" -n "$gateway_app" \
      --revision "$target" --query "properties.template.containers[0].image" -o tsv)"
  done

  # Notifications a jobs nemajú traffic splitting — nasadíme im image rovnakého releasu.
  local tag="${target_image##*:}" registry="${target_image%/*}"
  summary "" "| Worker / job | Revízia | Image |" "|---|---|---|"
  cmd_deploy_workers "$env" "$registry" "$tag" "rb-${tag:0:7}-$(date +%H%M%S)"
}

# --- main --------------------------------------------------------------------

command="${1:-}"
shift || true
case "$command" in
  deploy) cmd_deploy "$@" ;;
  stage) cmd_stage "$@" ;;
  swap) cmd_swap "$@" ;;
  deploy-workers)
    summary "### ⚙️ Workers a jobs · \`${1:-}\`" "" "| Služba | Revízia | Image |" "|---|---|---|"
    cmd_deploy_workers "$@"
    ;;
  cleanup) cmd_cleanup "$@" ;;
  rollback) cmd_rollback "$@" ;;
  wait-revision) wait_for_revision "$@" ;;
  *)
    sed -n '3,13p' "$0"
    exit 2
    ;;
esac
