#!/usr/bin/env bash
# Testy scripts/release-notes.sh s falošným `gh` (nič na GitHub nevolá).
# Spustenie: tests/scripts/release-notes.test.sh
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/../.." && pwd)"
WORK="$(mktemp -d)"
trap 'rm -rf "$WORK"' EXIT

# Falošný gh: zapíše volanie a podľa cesty vráti pripravenú odpoveď. --jq aplikuje cez skutočné jq.
cat >"$WORK/gh" <<'EOF'
#!/usr/bin/env bash
echo "$*" >>"$FAKE_LOG"
path="$2"; filter="."
[[ "${3:-}" == "--jq" ]] && filter="$4"
case "$path" in
  */compare/*)
    [[ "${FAKE_FAIL:-}" == true ]] && { echo "HTTP 404" >&2; exit 1; }
    body="$FAKE_COMPARE" ;;
  */workflows/*/runs*) body='{"workflow_runs":[{"id":3},{"id":2}]}' ;;
  */runs/3/jobs) body='{"jobs":[{"name":"Production · staging → swap","conclusion":"skipped"}]}' ;;
  */runs/2/jobs) body="{\"jobs\":[{\"name\":\"Production · staging → swap\",\"conclusion\":\"${FAKE_PROD_CONCLUSION:-success}\"}]}" ;;
  */runs/2) body='{"head_sha":"1111111111111111111111111111111111111111"}' ;;
  *) exit 1 ;;
esac
if [[ "$filter" == "." ]]; then printf '%s' "$body"; else jq -r "$filter" <<<"$body"; fi
EOF
chmod +x "$WORK/gh"

OLD=1111111111111111111111111111111111111111
NEW=2222222222222222222222222222222222222222
# shellcheck disable=SC2016 # backticky sú súčasť testovacích dát
AHEAD='{"status":"ahead","total_commits":5,"commits":[
  {"commit":{"message":"Prevádzkový dashboard (#19)\n\ndetail tela commitu"},"author":{"login":"mino"}},
  {"commit":{"message":"Fix teardown output (#16)"},"author":{"login":"mino"}},
  {"commit":{"message":"Fixture pre testy objednávok"},"author":{"login":"mino"}},
  {"commit":{"message":"Infra: Redis (#17)","author":{"name":"Bot"}},"author":null},
  {"commit":{"message":"Skrytý <!-- komentár a `kód`"},"author":null}]}'

failures=0
out=""

# run <from|-> [VAR=hodnota...]: spustí skript (from "-" = zistiť z histórie) a uloží výstup do $out.
run() {
  local from="$1"
  shift
  : >"$WORK/log"
  local args=("$NEW")
  [[ "$from" != "-" ]] && args+=("$from")
  out="$(env PATH="$WORK:$PATH" FAKE_LOG="$WORK/log" GITHUB_REPOSITORY=o/r GITHUB_SERVER_URL=https://gh "$@" \
    "$ROOT/scripts/release-notes.sh" "${args[@]}" 2>&1)" || { echo "FAIL skript skončil s $?"; failures=$((failures + 1)); }
}
has() { if [[ "$out" == *"$2"* ]]; then echo "ok   $1"; else echo "FAIL $1: chýba '$2'"; printf '     %s\n' "$out"; failures=$((failures + 1)); fi; }
lacks() { if [[ "$out" != *"$2"* ]]; then echo "ok   $1"; else echo "FAIL $1: nemá obsahovať '$2'"; failures=$((failures + 1)); fi; }

run "$NEW";                                   has "bez zmien" "Bez zmien"
run "latest";                                 has "neplatný SHA = prvé nasadenie" "prvé nasadenie"
run - FAKE_PROD_CONCLUSION=failure;           has "bez úspešného prod jobu = prvé nasadenie" "prvé nasadenie"

run - FAKE_COMPARE="$AHEAD"
has   "prod SHA z posledného úspešného prod jobu" "Zmeny od \`1111111\`"
if grep -q "repos/o/r/compare/$OLD...$NEW" "$WORK/log"; then echo "ok   volá compare so správnymi SHA"; else echo "FAIL volá compare so správnymi SHA"; failures=$((failures + 1)); fi

run "$OLD" FAKE_COMPARE="$AHEAD"
has   "počet commitov a diff" "**5** commitov · [celý diff](https://gh/o/r/compare/1111111...2222222)"
has   "odkaz na PR" "- Prevádzkový dashboard ([#19](https://gh/o/r/pull/19)) · @mino"
lacks "len prvý riadok správy" "detail tela commitu"
has   "oprava v sekcii Opravy" $'**🐛 Opravy**\n\n- Fix teardown output'
has   "Fixture nie je oprava" $'**✨ Zmeny**\n\n- Prevádzkový dashboard ([#19](https://gh/o/r/pull/19)) · @mino\n- Fixture'
has   "infra sekcia, autor bez účtu" "- Infra: Redis ([#17](https://gh/o/r/pull/17)) · @Bot"
has   "HTML a backticky sú escapované" "Skrytý &lt;!-- komentár a 'kód' · @neznámy"
lacks "úplný zoznam bez upozornenia" "Zobrazených prvých"

run "$OLD" FAKE_COMPARE="${AHEAD/\"total_commits\":5/\"total_commits\":300}"
has   "upozornenie na neúplný zoznam" "Zobrazených prvých 5 z 300 commitov"

run "$OLD" FAKE_COMPARE='{"status":"behind","total_commits":0,"commits":[]}'
has "návrat na staršiu verziu" "návrat na staršiu verziu"
run "$OLD" FAKE_FAIL=true
has "chyba GitHub API nezhodí" "nepodarilo načítať"
run "$OLD" FAKE_COMPARE='<html>rate limit</html>'
has "neplatný JSON nezhodí" "neočakávanú odpoveď"

if [[ "$failures" -gt 0 ]]; then
  echo "$failures test(ov) zlyhalo"
  exit 1
fi
echo "Všetky testy prešli"
