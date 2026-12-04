#!/usr/bin/env bash
# Testy scripts/release-notes.sh s falošným `gh` (nič na GitHub nevolá).
# Spustenie: tests/scripts/release-notes.test.sh
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
WORK="$(mktemp -d)"
trap 'rm -rf "$WORK"' EXIT

cat >"$WORK/gh" <<'EOF'
#!/usr/bin/env bash
[[ "${FAKE_FAIL:-}" == true ]] && { echo "HTTP 404" >&2; exit 1; }
printf '%s' "$FAKE_COMPARE"
EOF
chmod +x "$WORK/gh"

OLD=1111111111111111111111111111111111111111
NEW=2222222222222222222222222222222222222222
AHEAD='{"status":"ahead","total_commits":3,"commits":[
  {"commit":{"message":"Prevádzkový dashboard (#19)\n\ndetail"},"author":{"login":"miño"}},
  {"commit":{"message":"Fix teardown output (#16)"},"author":{"login":"miño"}},
  {"commit":{"message":"Infra: Redis (#17)","author":{"name":"Bot"}},"author":null}]}'

failures=0

# check <popis> <očakávaný text> <from> <to> [VAR=hodnota...]
check() {
  local name="$1" want="$2" from="$3" to="$4"
  shift 4
  local out
  out="$(env PATH="$WORK:$PATH" GITHUB_REPOSITORY=o/r GITHUB_SERVER_URL=https://gh "$@" \
    "$ROOT/scripts/release-notes.sh" "$from" "$to" 2>&1)" || { echo "FAIL $name: exit $?"; failures=$((failures + 1)); return; }
  if [[ "$out" == *"$want"* ]]; then
    echo "ok   $name"
  else
    echo "FAIL $name: chýba '$want' vo výstupe:"; printf '     %s\n' "$out"
    failures=$((failures + 1))
  fi
}

check "prvé nasadenie (tag latest)"  "Prvé nasadenie"                                "latest" "$NEW"
check "prvé nasadenie (prázdne)"     "Prvé nasadenie"                                ""       "$NEW"
check "bez zmien"                    "Bez zmien"                                     "$NEW"   "$NEW"
check "počet commitov a diff"        "**3** commitov · [celý diff](https://gh/o/r/compare/1111111...2222222)" "$OLD" "$NEW" FAKE_COMPARE="$AHEAD"
check "odkaz na PR"                  "- Prevádzkový dashboard ([#19](https://gh/o/r/pull/19)) · @miño" "$OLD" "$NEW" FAKE_COMPARE="$AHEAD"
check "len prvý riadok správy"       "Prevádzkový dashboard ([#19]"                  "$OLD"   "$NEW" FAKE_COMPARE="$AHEAD"
check "oprava v sekcii Opravy"       $'**🐛 Opravy**\n\n- Fix teardown output'       "$OLD"   "$NEW" FAKE_COMPARE="$AHEAD"
check "infra sekcia, autor bez účtu" $'**🏗️ Infra a pipeline**\n\n- Infra: Redis ([#17](https://gh/o/r/pull/17)) · @Bot' "$OLD" "$NEW" FAKE_COMPARE="$AHEAD"
check "návrat na staršiu verziu"     "návrat na staršiu verziu"                      "$OLD"   "$NEW" FAKE_COMPARE='{"status":"behind","total_commits":0,"commits":[]}'
check "chyba GitHub API nezhodí"     "nepodarilo načítať"                            "$OLD"   "$NEW" FAKE_FAIL=true

if [[ "$failures" -gt 0 ]]; then
  echo "$failures test(ov) zlyhalo"
  exit 1
fi
echo "Všetky testy prešli"
