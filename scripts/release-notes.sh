#!/usr/bin/env bash
# Release notes v Markdowne: commity medzi verziou v prode a nasadzovaným commitom.
#
#   scripts/release-notes.sh <sha-v-prode|""> <nový-sha>
#
# Potrebuje `gh` s GH_TOKEN (contents: read) a GITHUB_REPOSITORY. Prázdny alebo neplatný prvý SHA
# (napr. tag `latest` alebo placeholder image) = prvé nasadenie, vypíše sa len nový commit.
set -euo pipefail

from="${1:-}"
to="${2:?Použitie: release-notes.sh <sha-v-prode> <nový-sha>}"
repo="${GITHUB_REPOSITORY:?GITHUB_REPOSITORY nie je nastavené}"
server="${GITHUB_SERVER_URL:-https://github.com}"

echo "### 📝 Release notes"
echo ""

if [[ ! "$from" =~ ^[0-9a-f]{40}$ ]]; then
  echo "Prvé nasadenie do produkcie (v prode zatiaľ nebeží žiadna verzia z pipeline) - commit \`${to:0:7}\`."
  exit 0
fi

if [[ "$from" == "$to" ]]; then
  echo "Bez zmien - prod už beží na \`${to:0:7}\`."
  exit 0
fi

compare="$(gh api "repos/$repo/compare/$from...$to")" || {
  echo "⚠️ Zmeny sa nepodarilo načítať (\`$from...$to\`)."
  exit 0
}

status="$(jq -r '.status' <<<"$compare")"
if [[ "$status" != ahead ]]; then
  echo "⚠️ Nasadzovaný commit \`${to:0:7}\` nie je novší ako prod \`${from:0:7}\` (stav \`$status\`) - ide o návrat na staršiu verziu?"
  exit 0
fi

total="$(jq -r '.total_commits' <<<"$compare")"
echo "Zmeny od \`${from:0:7}\` (aktuálne v prode) po \`${to:0:7}\`: **$total** commitov · [celý diff]($server/$repo/compare/${from:0:7}...${to:0:7})"
echo ""

# Riadok: "<sekcia>\t- <titulok s odkazom na PR> · @autor"
lines="$(jq -r --arg url "$server/$repo" '
  .commits[]
  | (.commit.message | split("\n")[0]) as $title
  | ($title | ascii_downcase) as $t
  | (if ($t | test("^(fix|oprav|hotfix)")) then "🐛 Opravy"
     elif ($t | test("^(infra|bicep|ci|deploy|teardown)")) then "🏗️ Infra a pipeline"
     else "✨ Zmeny" end) as $section
  | ($title | gsub("\\(#(?<n>[0-9]+)\\)$"; "([#\(.n)](\($url)/pull/\(.n)))")) as $linked
  | "\($section)\t- \($linked) · @\(.author.login // .commit.author.name)"
' <<<"$compare")"

for section in "✨ Zmeny" "🐛 Opravy" "🏗️ Infra a pipeline"; do
  items="$(awk -F'\t' -v s="$section" '$1 == s { print $2 }' <<<"$lines")"
  [[ -z "$items" ]] && continue
  echo "**$section**"
  echo ""
  echo "$items"
  echo ""
done
