#!/usr/bin/env bash
# Release notes v Markdowne: commity medzi verziou v prode a nasadzovaným commitom.
#
#   scripts/release-notes.sh <nový-sha> [<sha-v-prode>]
#
# Bez druhého argumentu sa verzia v prode zistí z histórie GitHub Actions: commit posledného
# úspešného behu Deploy, v ktorom prešiel job Production. Azure netreba - prihlásenie v jobe
# prepare je testová identita a na prod nevidí. Ručný rollback cez scripts/release.sh mimo
# pipeline sa tu neprejaví.
#
# Potrebuje `gh` s GH_TOKEN (actions: read, contents: read), `jq` a GITHUB_REPOSITORY.
# Nikdy nezhodí deploy: pri akejkoľvek chybe vypíše upozornenie a skončí s 0.
set -uo pipefail

to="${1:?Použitie: release-notes.sh <nový-sha> [<sha-v-prode>]}"
from="${2:-}"
repo="${GITHUB_REPOSITORY:?GITHUB_REPOSITORY nie je nastavené}"
server="${GITHUB_SERVER_URL:-https://github.com}"
workflow="${DEPLOY_WORKFLOW:-deploy.yml}"

warn() { echo "⚠️ $1"; exit 0; }

last_prod_sha() {
  local id conclusion
  for id in $(gh api "repos/$repo/actions/workflows/$workflow/runs?branch=main&status=success&per_page=20" \
    --jq '.workflow_runs[].id' 2>/dev/null); do
    conclusion="$(gh api "repos/$repo/actions/runs/$id/jobs" \
      --jq '[.jobs[] | select(.name | startswith("Production")) | .conclusion][0] // ""' 2>/dev/null)"
    if [[ "$conclusion" == success ]]; then
      gh api "repos/$repo/actions/runs/$id" --jq '.head_sha' 2>/dev/null
      return
    fi
  done
}

echo "### 📝 Release notes"
echo ""

[[ -n "$from" ]] || from="$(last_prod_sha)"

if [[ ! "$from" =~ ^[0-9a-f]{40}$ ]]; then
  echo "V histórii nie je úspešné nasadenie do produkcie - zrejme prvé nasadenie (commit \`${to:0:7}\`)."
  exit 0
fi

if [[ "$from" == "$to" ]]; then
  echo "Bez zmien - prod už beží na \`${to:0:7}\`."
  exit 0
fi

compare="$(gh api "repos/$repo/compare/$from...$to" 2>/dev/null)" || warn "Zmeny sa nepodarilo načítať (\`${from:0:7}...${to:0:7}\`)."
status="$(jq -er '.status' <<<"$compare" 2>/dev/null)" || warn "GitHub vrátil neočakávanú odpoveď pre \`${from:0:7}...${to:0:7}\`."

if [[ "$status" != ahead ]]; then
  warn "Nasadzovaný commit \`${to:0:7}\` nie je novší ako prod \`${from:0:7}\` (stav \`$status\`) - ide o návrat na staršiu verziu?"
fi

total="$(jq -r '.total_commits' <<<"$compare")"
shown="$(jq -r '.commits | length' <<<"$compare")"
echo "Zmeny od \`${from:0:7}\` (aktuálne v prode) po \`${to:0:7}\`: **$total** commitov · [celý diff]($server/$repo/compare/${from:0:7}...${to:0:7})"
echo ""

# Riadok: "<sekcia>\t- <titulok s odkazom na PR> · @autor". Titulok je z commitu, preto sa
# escapujú znaky, ktoré by v step summary rozbili formát alebo skryli zvyšok (`<!--`).
lines="$(jq -r --arg url "$server/$repo" '
  .commits[]
  | (.commit.message | split("\n")[0] | gsub("\t"; " ") | gsub("<"; "&lt;") | gsub(">"; "&gt;") | gsub("`"; "'"'"'")) as $title
  | ($title | ascii_downcase) as $t
  | (if ($t | test("^(fix(es|ed)?|hotfix)\\b|^oprav")) then "🐛 Opravy"
     elif ($t | test("^(infra|bicep|ci|deploy|teardown)\\b")) then "🏗️ Infra a pipeline"
     else "✨ Zmeny" end) as $section
  | ($title | gsub("\\(#(?<n>[0-9]+)\\)$"; "([#\(.n)](\($url)/pull/\(.n)))")) as $linked
  | "\($section)\t- \($linked) · @\(.author.login // .commit.author.name // "neznámy")"
' <<<"$compare" 2>/dev/null)" || warn "Zoznam zmien sa nepodarilo spracovať."

for section in "✨ Zmeny" "🐛 Opravy" "🏗️ Infra a pipeline"; do
  items="$(awk -F'\t' -v s="$section" '$1 == s { print $2 }' <<<"$lines")"
  [[ -z "$items" ]] && continue
  echo "**$section**"
  echo ""
  echo "$items"
  echo ""
done

if [[ "$shown" -lt "$total" ]]; then
  echo "_Zobrazených prvých $shown z $total commitov._"
fi
exit 0
