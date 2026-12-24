#!/usr/bin/env bash
# Teile der Core-Tests für parallele Jobs (ci.yml), nach Dauer gemessen am 24.12.2026 (je rund 90 s).
# `rest` führt alles aus, was die anderen Teile nicht nennen. So geht ein neuer Namespace nie verloren.
#   core-tests.sh editorial|forecasts|rest [weitere Optionen für dotnet test]
set -euo pipefail

FEATURES=Tauchplaetze.Core.Tests.Features
EDITORIAL=("$FEATURES.Editorial" "$FEATURES.Content" "$FEATURES.Reports")
FORECASTS=("$FEATURES.Forecasts" "$FEATURES.FillingStations")

case "${1:-}" in
  editorial) filter=(--filter-namespace "${EDITORIAL[@]}") ;;
  forecasts) filter=(--filter-namespace "${FORECASTS[@]}") ;;
  rest) filter=(--filter-not-namespace "${EDITORIAL[@]}" "${FORECASTS[@]}") ;;
  *) echo "Aufruf: core-tests.sh editorial|forecasts|rest" >&2; exit 2 ;;
esac
shift

dotnet test --project src/Tauchplaetze.Core.Tests/Tauchplaetze.Core.Tests.csproj --no-build "$@" "${filter[@]}"
