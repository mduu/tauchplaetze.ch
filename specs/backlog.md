# Backlog

Ideen, die noch nicht eingeplant sind. Neue Einträge oben. Geplante Arbeit steht in [stories/](stories/).

## Read-only MCP Server

**Stand:** Idee, 05.12.2026 (Marc).

**Anlass:** Leute fragen zunehmend einen Assistenten (Claude, ChatGPT), wo sie am Wochenende tauchen sollen. Ein MCP Server macht tauchplaetze.ch dort zur Quelle mit echten Daten.

- **Werkzeuge, nur lesend:**
  - `search_sites`: Plätze nach Ort, Umkreis oder Gewässer suchen.
  - `get_site`: Einstiege, Tiefe, Parkierung, Verbote und Notfallnummern eines Platzes.
  - `get_forecast`: Tauch-Index und Faktoren für einen Platz und ein Datum.
  - `best_sites`: die besten Plätze für eine Region und ein Datum, sortiert nach Index.
- **Keine Meldungen und Beiträge über MCP.** Das braucht Anmeldung und mehr Moderation.
- **Vorher die Lizenzen prüfen (ADR-007):** Die Daten jeder Quelle gehen an Dritte weiter. Jede Antwort nennt die Quelle.
- **Jede Antwort zur Prognose sagt:** Der Index ist ein Indikator, keine Garantie.
- **Umsetzung:** `ModelContextProtocol.AspNetCore` in `Tauchplaetze.Web`. Die Werkzeuge rufen nur die bestehenden Queries auf. Aufwand etwa 1 bis 2 Tage.
- **Als Experiment:** Nutzung zählen und den Server in den Connector-Verzeichnissen von Claude und ChatGPT einreichen. Nach einer Saison anhand der Zahlen entscheiden. Günstigere Alternative zuerst prüfen: `llms.txt` und eine öffentliche JSON-API.
