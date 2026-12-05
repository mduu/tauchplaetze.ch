#!/usr/bin/env bash
# Screenshots der neuen Funktionen für Instagram (Story 010, «Screenshot»).
# Für jeden Eintrag in news.json mit id und screenshot, der jünger als 60 Tage ist und noch kein Bild hat:
# Seite in Handybreite öffnen und als social/news/{id}.png ablegen. Ein vorhandenes Bild bleibt.
# Aufruf nach dem Deploy: APP_URL=https://tauchplaetze.ch STORAGE_ACCOUNT=… .github/scripts/news-screenshots.sh
set -euo pipefail

: "${APP_URL:?APP_URL fehlt}"
: "${STORAGE_ACCOUNT:?STORAGE_ACCOUNT fehlt}"
NEWS=src/Tauchplaetze.Core/Features/Echolot/news.json
CONTAINER=social
since=$(date -u -d '60 days ago' +%F)

missing=()
while IFS= read -r id; do
  exists=$(az storage blob exists --account-name "$STORAGE_ACCOUNT" --container-name "$CONTAINER" --name "news/$id.png" --auth-mode login --query exists -o tsv)
  [ "$exists" = "true" ] || missing+=("$id")
done < <(jq -r --arg since "$since" '.[] | select(.id and .screenshot and .instagram != false and .date >= $since) | .id' "$NEWS")

if [ ${#missing[@]} -eq 0 ]; then
  echo "Kein Screenshot fällig."
  exit 0
fi

echo "Screenshots für: ${missing[*]}"
work=$(mktemp -d)
npm install --prefix "$work" --no-save --silent playwright@1.49.1
"$work/node_modules/.bin/playwright" install --with-deps chromium > /dev/null

for id in "${missing[@]}"; do
  path=$(jq -r --arg id "$id" '.[] | select(.id == $id) | .screenshot.path' "$NEWS")
  selector=$(jq -r --arg id "$id" '.[] | select(.id == $id) | .screenshot.selector // ""' "$NEWS")
  file="$work/$id.png"
  NODE_PATH="$work/node_modules" URL="$APP_URL$path" SELECTOR="$selector" FILE="$file" node .github/scripts/news-screenshot.mjs
  az storage blob upload --account-name "$STORAGE_ACCOUNT" --container-name "$CONTAINER" --name "news/$id.png" --file "$file" \
    --content-type image/png --auth-mode login --overwrite false --only-show-errors > /dev/null
  echo "news/$id.png abgelegt."
done
