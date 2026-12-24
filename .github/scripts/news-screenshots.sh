#!/usr/bin/env bash
# Screenshots der neuen Funktionen für Instagram (Story 010, «Screenshot»). Das Fenster von 60 Tagen folgt SocialRules.EcholotMaxAgeDays.
# Drei Schritte in drei Jobs (deploy.yml): Nur `capture` führt npm-Pakete aus, und nur dieser Job hat keinen Zugang zu Azure.
#   STORAGE_ACCOUNT=… news-screenshots.sh due                              fällige IDs, durch Leerzeichen getrennt
#   APP_URL=https://tauchplaetze.ch IDS="…" news-screenshots.sh capture <ordner>
#   STORAGE_ACCOUNT=… IDS="…" news-screenshots.sh upload <ordner>
set -euo pipefail

NEWS=src/Tauchplaetze.Core/Features/Echolot/news.json
TOOL=.github/scripts/screenshots
CONTAINER=social
MAX_BYTES=10000000

due() {
  : "${STORAGE_ACCOUNT:?STORAGE_ACCOUNT fehlt}"
  local since id exists missing=()
  since=$(date -u -d '60 days ago' +%F)
  while IFS= read -r id; do
    if ! exists=$(az storage blob exists --account-name "$STORAGE_ACCOUNT" --container-name "$CONTAINER" --name "news/$id.png" --auth-mode login --query exists -o tsv); then
      echo "::warning::Kein Zugriff auf news/$id.png (Rolle der CI auf dem Container social, doc/go-live.md)." >&2
      continue
    fi
    [ "$exists" = "true" ] || missing+=("$id")
  done < <(jq -r --arg since "$since" '.[] | select(.id and .screenshot and .instagram != false and .date >= $since) | .id' "$NEWS")
  echo "${missing[*]-}"
}

capture() {
  : "${APP_URL:?APP_URL fehlt}"
  local out=$1 id path selector click ready center width
  mkdir -p "$out"
  npm ci --prefix "$TOOL" --ignore-scripts --silent
  "$TOOL/node_modules/.bin/playwright" install --with-deps chromium > /dev/null
  for id in $IDS; do
    path=$(jq -r --arg id "$id" '.[] | select(.id == $id) | .screenshot.path' "$NEWS")
    selector=$(jq -r --arg id "$id" '.[] | select(.id == $id) | .screenshot.selector // ""' "$NEWS")
    click=$(jq -r --arg id "$id" '.[] | select(.id == $id) | .screenshot.click // ""' "$NEWS")
    ready=$(jq -r --arg id "$id" '.[] | select(.id == $id) | .screenshot.ready // ""' "$NEWS")
    center=$(jq -r --arg id "$id" '.[] | select(.id == $id) | .screenshot.center // ""' "$NEWS")
    width=$(jq -r --arg id "$id" '.[] | select(.id == $id) | .screenshot.width // ""' "$NEWS")
    if ! URL="$APP_URL$path" SELECTOR="$selector" CLICK="$click" READY="$ready" CENTER="$center" WIDTH="$width" FILE="$out/$id.png" node "$TOOL/news-screenshot.mjs"; then
      echo "::warning::Screenshot für $id gescheitert, der Post erscheint ohne Bild."
    fi
  done
}

is_png() {
  [ -f "$1" ] && [ ! -L "$1" ] \
    && [ "$(wc -c < "$1")" -le "$MAX_BYTES" ] \
    && [ "$(head -c 8 "$1" | od -An -tx1 | tr -d ' \n')" = "89504e470d0a1a0a" ]
}

# Die Dateien stammen aus dem Job mit den npm-Paketen. Darum zählen nur erwartete Namen mit einem PNG als Inhalt.
upload() {
  : "${STORAGE_ACCOUNT:?STORAGE_ACCOUNT fehlt}"
  local in=$1 id
  for id in $IDS; do
    if ! is_png "$in/$id.png"; then
      echo "::warning::Kein brauchbarer Screenshot für $id."
      continue
    fi
    if ! az storage blob upload --account-name "$STORAGE_ACCOUNT" --container-name "$CONTAINER" --name "news/$id.png" --file "$in/$id.png" \
      --content-type image/png --auth-mode login --overwrite false --only-show-errors > /dev/null; then
      echo "::warning::Screenshot für $id nicht abgelegt."
      continue
    fi
    echo "news/$id.png abgelegt."
  done
}

case "${1:-}" in
  due) due ;;
  capture) : "${IDS:?IDS fehlt}"; capture "${2:?Ordner fehlt}" ;;
  upload) : "${IDS:?IDS fehlt}"; upload "${2:?Ordner fehlt}" ;;
  *) echo "Aufruf: news-screenshots.sh due|capture <ordner>|upload <ordner>" >&2; exit 2 ;;
esac
