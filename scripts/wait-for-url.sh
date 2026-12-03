#!/usr/bin/env bash
# Čaká, kým URL vráti HTTP 2xx. Použitie: scripts/wait-for-url.sh <url> [timeout-sekúnd=300]
set -euo pipefail

URL="${1:?Použitie: $0 <url> [timeout-sekúnd]}"
TIMEOUT="${2:-300}"
waited=0

until status="$(curl -s -o /dev/null -w '%{http_code}' --max-time 10 "$URL")" && [[ "$status" =~ ^2 ]]; do
  if ((waited >= TIMEOUT)); then
    echo "✖ $URL neodpovedá ani po ${TIMEOUT}s (posledný HTTP status: ${status:-žiadny})" >&2
    exit 1
  fi
  sleep 5
  waited=$((waited + 5))
  if ((waited % 30 == 0)); then
    echo "… stále čakám na $URL (${waited}s, HTTP ${status:-–})"
  fi
done
echo "✔ $URL odpovedá (HTTP $status po ${waited}s)"
