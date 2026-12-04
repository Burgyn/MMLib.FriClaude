#!/usr/bin/env bash
# Testy čakania na revíziu v scripts/release.sh s falošným `az` (nič v Azure nevolá).
# Spustenie: tests/scripts/release.test.sh
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
WORK="$(mktemp -d)"
trap 'rm -rf "$WORK"' EXIT

# Falošný az vráti FAKE_REVISION ako výstup `revision show` (bez úpravy, aj bez nového riadku na konci).
cat >"$WORK/az" <<'EOF'
#!/usr/bin/env bash
case "$1 $2 $3" in
  "containerapp revision show")
    [[ "${FAKE_FAIL:-}" == true ]] && { echo "ResourceNotFound" >&2; exit 1; }
    printf '%s' "$FAKE_REVISION" ;;
  "containerapp logs show") echo "fake logs" ;;
esac
EOF
chmod +x "$WORK/az"

failures=0

# check <popis> <očakávaný exit> <očakávaný text vo výstupe> [VAR=hodnota...]
check() {
  local name="$1" want_exit="$2" want_text="$3"
  shift 3
  set +e
  out="$(env PATH="$WORK:$PATH" HEALTH_TIMEOUT_SECONDS=0 "$@" \
    "$ROOT/scripts/release.sh" wait-revision rg-x ca-x ca-x--v1 2>&1)"
  local code=$?
  set -e
  if [[ "$code" == "$want_exit" && "$out" == *"$want_text"* ]]; then
    echo "ok   $name"
  else
    echo "FAIL $name: exit=$code (čakal som $want_exit), výstup: $out"
    failures=$((failures + 1))
  fi
}

check "zdravá revízia bez nového riadku na konci" 0 "je zdravá"            FAKE_REVISION='Running|Healthy|Provisioned|1'
check "škáluje na nulu"                            0 "škáluje na nulu"      FAKE_REVISION='ScaledToZero|None|Provisioned|0'
check "prázdny health neposunie polia"             0 "škáluje na nulu"      FAKE_REVISION='ScaledToZero||Provisioned|0'
check "zlyhaná revízia"                            1 "zlyhala"              FAKE_REVISION='Failed|Unhealthy|Provisioned|0'
check "az zlyhá - jasná chyba po timeoute"         1 "nie je zdravá ani po" FAKE_FAIL=true

[[ "$failures" == 0 ]] || { echo "$failures test(ov) zlyhalo"; exit 1; }
echo "Všetky testy prešli"
