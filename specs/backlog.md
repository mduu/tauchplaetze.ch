# Backlog

Ideen, die noch nicht eingeplant sind. Neue Einträge oben. Geplante Arbeit steht in [stories/](stories/).

## Gewässer Index
- Auf der Gewässer-Seite für jedes Gewässer den Index des Gewässers anzeigen

## Gewässer 3D
- 3D Modelle (in kleinerer Auflösung als die der Tauchplätze)
- Einschätzung wo ein Gewässer grob wie steil und tief abfällt

## iOS-App mit erweitertem watchOS-Support

**Stand:** Idee, 05.12.2026 (Marc). Android später, das Konto ist noch nicht freigeschaltet.

**Anlass:** Die Roadmap sagt: zuerst PWA, native Apps nur, wenn die Web-App trägt. Eine App lohnt sich nur mit dem, was das Web nicht kann.

- **Watch Ultra als Sensor:** Die Uhr misst beim Tauchen Wassertemperatur und Tiefe. Nach dem Tauchgang geht das Profil als Meldung an den Platz: Temperatur je Tiefe, also die gemessene Sprungschicht. Das verbessert die Prognose ohne Tipparbeit.
  - Abgrenzung: kein Logbuch und kein Tauchcomputer. Die App zeigt unter Wasser nichts Sicherheitsrelevantes an.
  - Abklären: Für Tiefen über 6 m braucht die Submersion API eine Berechtigung von Apple.
- **Complication und Widget:** Index des Tages für die Lieblingsplätze, direkt auf Zifferblatt und Homescreen.
- **Push:** „Am Samstag Index 8 am Walensee“. Das deckt auch Web Push der PWA ab (iOS ab 16.4).
- **Offline am Platz:** Einstieg, Parkierung, Notfallnummern ohne Empfang. Das deckt auch die PWA ab.
- **Entscheid:** Nur der Sensor-Teil ist ohne App nicht möglich. Erst bauen, wenn die PWA trägt und Taucher mit Watch Ultra mitmachen wollen. Aufwand deutlich grösser als bei der PWA, dazu die Prüfung durch Apple.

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
