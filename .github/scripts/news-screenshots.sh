#!/usr/bin/env bash
# Screenshots der neuen Funktionen für Instagram (Story 010, «Screenshot»). Das Fenster von 60 Tagen folgt SocialRules.EcholotMaxAgeDays.
# Aufruf nach dem Deploy: APP_URL=https://tauchplaetze.ch STORAGE_ACCOUNT=… .github/scripts/news-screenshots.sh
set -euo pipefail

: "${APP_URL:?APP_URL fehlt}"
: "${STORAGE_ACCOUNT:?STORAGE_ACCOUNT fehlt}"
NEWS=src/Tauchplaetze.Core/Features/Echolot/news.json
TOOL=.github/scripts/screenshots
CONTAINER=social
since=$(date -u -d '60 days ago' +%F)

missing=()
while IFS= read -r id; do
  if ! exists=$(az storage blob exists --account-name "$STORAGE_ACCOUNT" --container-name "$CONTAINER" --name "news/$id.png" --auth-mode login --query exists -o tsv); then
    echo "::warning::Kein Zugriff auf news/$id.png (Rolle der CI auf dem Container social, doc/go-live.md)."
    continue
  fi
  [ "$exists" = "true" ] || missing+=("$id")
done < <(jq -r --arg since "$since" '.[] | select(.id and .screenshot and .instagram != false and .date >= $since) | .id' "$NEWS")

if [ ${#missing[@]} -eq 0 ]; then
  echo "Kein Screenshot fällig."
  exit 0
fi

echo "Screenshots für: ${missing[*]}"
npm ci --prefix "$TOOL" --ignore-scripts --silent
"$TOOL/node_modules/.bin/playwright" install --with-deps chromium > /dev/null
work=$(mktemp -d)

for id in "${missing[@]}"; do
  path=$(jq -r --arg id "$id" '.[] | select(.id == $id) | .screenshot.path' "$NEWS")
  selector=$(jq -r --arg id "$id" '.[] | select(.id == $id) | .screenshot.selector // ""' "$NEWS")
  click=$(jq -r --arg id "$id" '.[] | select(.id == $id) | .screenshot.click // ""' "$NEWS")
  ready=$(jq -r --arg id "$id" '.[] | select(.id == $id) | .screenshot.ready // ""' "$NEWS")
  file="$work/$id.png"
  if ! URL="$APP_URL$path" SELECTOR="$selector" CLICK="$click" READY="$ready" FILE="$file" node "$TOOL/news-screenshot.mjs"; then
    echo "::warning::Screenshot für $id gescheitert, der Post erscheint ohne Bild."
    continue
  fi

  if ! az storage blob upload --account-name "$STORAGE_ACCOUNT" --container-name "$CONTAINER" --name "news/$id.png" --file "$file" \
    --content-type image/png --auth-mode login --overwrite false --only-show-errors > /dev/null; then
    echo "::warning::Screenshot für $id nicht abgelegt."
    continue
  fi

  echo "news/$id.png abgelegt."
done
