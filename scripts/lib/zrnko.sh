#!/usr/bin/env bash
# Spoločné premenné a pomocné funkcie pre deploy skripty Zrnka.
# Použitie: source "$(dirname "$0")/lib/zrnko.sh"

# HTTP služby v poradí závislostí (najprv tie, ktoré nikoho nevolajú) — dôležité pre
# staging revízie v prod, kde volajúca služba dostane URL staging revízie závislosti.
# shellcheck disable=SC2034
ZRNKO_HTTP_SERVICES=(warehouse loyalty invoicing catalog orders gateway)

# Služby bez ingressu (single revision mode aj v prod).
# shellcheck disable=SC2034
ZRNKO_WORKER_SERVICES=(notifications)

# Container Apps Jobs (Zrnko.Jobs image, rôzne argumenty).
# shellcheck disable=SC2034
ZRNKO_JOBS=(traffic daily-report)

# Všetky image, ktoré pipeline builduje: <image name>=<projekt>.
# shellcheck disable=SC2034
ZRNKO_IMAGES=(
  "zrnko-gateway=src/Zrnko.Gateway"
  "zrnko-catalog=src/Zrnko.Catalog.Api"
  "zrnko-orders=src/Zrnko.Orders.Api"
  "zrnko-warehouse=src/Zrnko.Warehouse.Api"
  "zrnko-loyalty=src/Zrnko.Loyalty.Api"
  "zrnko-invoicing=src/Zrnko.Invoicing.Api"
  "zrnko-notifications=src/Zrnko.Notifications.Worker"
  "zrnko-jobs=src/Zrnko.Jobs"
)

# HTTP závislosti služieb (zhodné s infra/main.bicep).
zrnko_dependencies() {
  case "$1" in
    gateway) echo "catalog orders warehouse loyalty invoicing" ;;
    catalog) echo "warehouse" ;;
    orders) echo "catalog warehouse invoicing" ;;
    *) echo "" ;;
  esac
}

zrnko_rg() { echo "rg-zrnko-$1"; }
zrnko_app() { echo "ca-zrnko-$1-$2"; }       # zrnko_app <service> <env>
zrnko_job() { echo "caj-zrnko-$1-$2"; }      # zrnko_job <job> <env>
zrnko_revision() { echo "$1--$2"; }          # zrnko_revision <app> <suffix>

log() { printf '\033[1;36m▸ %s\033[0m\n' "$*"; }
ok() { printf '\033[1;32m✔ %s\033[0m\n' "$*"; }
warn() { printf '\033[1;33m⚠ %s\033[0m\n' "$*"; }
fail() {
  printf '\033[1;31m✖ %s\033[0m\n' "$*" >&2
  exit 1
}

group_start() {
  if [[ -n "${GITHUB_ACTIONS:-}" ]]; then echo "::group::$*"; else log "$*"; fi
}
group_end() {
  if [[ -n "${GITHUB_ACTIONS:-}" ]]; then echo "::endgroup::"; fi
}

# Zapíše markdown do job summary (ak beží v GitHub Actions), inak na stdout.
summary() {
  if [[ -n "${GITHUB_STEP_SUMMARY:-}" ]]; then
    printf '%s\n' "$@" >>"$GITHUB_STEP_SUMMARY"
  else
    printf '%s\n' "$@"
  fi
}

# Nastaví output kroku GitHub Actions (alebo vypíše lokálne).
set_output() {
  if [[ -n "${GITHUB_OUTPUT:-}" ]]; then
    printf '%s=%s\n' "$1" "$2" >>"$GITHUB_OUTPUT"
  else
    printf 'output %s=%s\n' "$1" "$2"
  fi
}
