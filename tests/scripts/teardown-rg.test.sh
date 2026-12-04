#!/usr/bin/env bash
# Testy rozhodovania scripts/teardown-rg.sh s falošným `az` (nič v Azure nevolá).
# Spustenie: tests/scripts/teardown-rg.test.sh
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
WORK="$(mktemp -d)"
trap 'rm -rf "$WORK"' EXIT

cat >"$WORK/az" <<'EOF'
#!/usr/bin/env bash
echo "$*" >>"$FAKE_LOG"
case "$1 $2" in
  "group exists")
    if [[ "${FAKE_IDENTITY_GONE:-}" == true && -s "$FAKE_LOG.deleted" ]]; then exit 1; fi
    [[ "${FAKE_EXISTS_FAILS:-}" == true ]] && exit 1
    # Ako skutočný az: bez -o nevypíše nič, ak je AZURE_CORE_OUTPUT=none.
    [[ "${AZURE_CORE_OUTPUT:-}" == none && " $* " != *" -o "* && " $* " != *" --output "* ]] && exit 0
    if [[ -s "$FAKE_LOG.deleted" ]]; then echo false; else echo "${FAKE_EXISTS-true}"; fi ;;
  "group show") echo "${FAKE_EXPIRES:-}" ;;
  "group delete") echo yes >"$FAKE_LOG.deleted" ;;
esac
EOF
chmod +x "$WORK/az"

today="$(TZ=Europe/Bratislava date +%F)"
failures=0

# check <popis> <očakávaný exit> <očakávané gone> <očakávané zmazanie 0|1> [VAR=hodnota...] [-- argumenty]
check() {
  local name="$1" want_exit="$2" want_gone="$3" want_deleted="$4"
  shift 4
  local vars=() args=()
  while [[ $# -gt 0 && "$1" != "--" ]]; do vars+=("$1"); shift; done
  [[ "${1:-}" == "--" ]] && shift && args=("$@")
  : >"$WORK/log"; rm -f "$WORK/log.deleted"; : >"$WORK/out"
  set +e
  env PATH="$WORK:$PATH" FAKE_LOG="$WORK/log" GITHUB_OUTPUT="$WORK/out" POLL_SECONDS=0 POLL_TIMES=2 \
    ${vars[@]+"${vars[@]}"} "$ROOT/scripts/teardown-rg.sh" rg-x ${args[@]+"${args[@]}"} >/dev/null 2>&1
  local code=$?
  set -e
  local gone deleted=0
  gone="$(sed -n 's/^gone=//p' "$WORK/out" | head -1)"
  [[ -s "$WORK/log.deleted" ]] && deleted=1
  if [[ "$code" == "$want_exit" && "$gone" == "$want_gone" && "$deleted" == "$want_deleted" ]]; then
    echo "ok   $name"
  else
    echo "FAIL $name: exit=$code gone=$gone deleted=$deleted (čakal som $want_exit/$want_gone/$want_deleted)"
    failures=$((failures + 1))
  fi
}

check "RG neexistuje"                 0 true  0 FAKE_EXISTS=false
check "bez tagu je chyba"             1 false 0 FAKE_EXPIRES=
check "dátum v budúcnosti"            0 false 0 FAKE_EXPIRES=2099-01-01
check "dnes je deň expiresOn"         0 true  1 FAKE_EXPIRES="$today"
check "dátum v minulosti"             0 true  1 FAKE_EXPIRES=2020-01-01
check "force cez premennú"            0 true  1 FAKE_EXPIRES=2099-01-01 FORCE=true
check "force bez tagu"                0 true  1 FAKE_EXPIRES= -- --force
check "dry-run nič nezmaže"           0 false 0 FAKE_EXPIRES=2020-01-01 DRY_RUN=true
check "identita zmizne počas mazania" 0 true  1 FAKE_EXPIRES=2020-01-01 FAKE_IDENTITY_GONE=true
check "AZURE_CORE_OUTPUT=none ako vo workflowe" 0 false 0 FAKE_EXPIRES=2099-01-01 AZURE_CORE_OUTPUT=none
check "prázdna odpoveď az je chyba"   1 ""    0 FAKE_EXISTS= FAKE_EXPIRES=2020-01-01
check "zlyhanie az exists je chyba"    1 ""    0 FAKE_EXISTS_FAILS=true FAKE_EXPIRES=2020-01-01
check "neznámy parameter"             1 ""    0 FAKE_EXPIRES= -- --bad

[[ "$failures" == 0 ]] || { echo "$failures test(ov) zlyhalo"; exit 1; }
echo "Všetky testy prešli"
