# Story 012: Live-Ansicht, Verlauf des Tages und Fehlerquote

**Status:** ✅ umgesetzt (09.12.2026)

## Ziel

Admins sehen auf der Seite «Analyse» sofort, ob ein Post auf Instagram oder eine andere Publikation Besucher bringt. Für den Betrieb zeigt die Seite, wie viel Verkehr gerade läuft, wie hoch die Fehlerquote ist und wann ein Deploy war. So fällt auf, ob ein Deploy Probleme macht. Baut auf Story 011 und ADR-014 auf.

## Entscheid Marc (09.12.2026)

- Die Zahlen pro Minute und pro Stunde liegen in der Datenbank. Sie überleben einen Neustart und einen Deploy.
- Live: die letzten 60 Minuten pro Minute. Verlauf des Tages: die letzten 24 Stunden pro Stunde.
- Fehlerquote und Marker für Deploys auf der Zeitachse.

## Was gezählt wird

| Auswertung | Inhalt | Aufbewahrung |
|---|---|---|
| Pro Minute (`UsageMinutes`) | Seitenaufrufe, neue Besucher, Bot-Anfragen, Bot-404, 404 von Menschen, alle Antworten der App, Antworten mit Status ab 500 | 48 Stunden |
| Pro Stunde (`UsageHours`) | Besucher (in der Stunde ihres ersten Aufrufs am Tag) und Seitenaufrufe | unbegrenzt |
| Herkunft pro Stunde (`UsageHourSources`) | Besucher pro Herkunft, wie `UsageSources` | unbegrenzt |
| Starts (`AppStarts`) | Zeit und Commit jedes Starts der App | unbegrenzt |

- **Fehlerquote:** Die Middleware meldet jede Antwort der App, auch Dateien, Bots, Admins und Endpunkte. Ein Status ab 500 ist ein Fehler. Eine Exception zählt als 500, ein Abbruch durch den Client nicht. Die Quote ist Fehler geteilt durch Antworten.
- **Deploy-Marker:** Beim Start vermerkt die App Zeit und Commit (`BuildCommit`, wie der Header `X-Build`), als letzten Schritt der Vorbereitung der Datenbank. Ein anderer Commit als beim Start davor ist ein Deploy, derselbe ein Neustart.
- **Zeit:** Minuten in UTC, Stunden in Schweizer Zeit. Die Seite zeigt alles in Schweizer Zeit. Bei der Umstellung im Herbst fallen zwei Stunden zusammen (in Kauf genommen).
- Datenschutz wie Story 011: nur Summen, keine IP, kein User-Agent.

## Auswertung

Oben auf `/admin/plattform/analyse`, vor den Tagen:

- **Live:** Kacheln mit den letzten 5 Minuten (Seitenaufrufe, Besucher, Anfragen, Fehler, Fehlerquote). Drei Diagramme über 60 Minuten: Verkehr (Seitenaufrufe, Besucher), Fehlerquote und Menschen und Bots (Seitenaufrufe gegen alle Anfragen von Bots, auch mit 404). Die Ansicht lädt alle 30 Sekunden neu.
- **Letzte 24 Stunden:** Verkehr, Fehlerquote und Menschen und Bots pro Stunde, dazu die 6 häufigsten Herkünfte mit Verlauf pro Stunde.
- **Marker:** senkrechte Linien in allen sechs Diagrammen von Live und den letzten 24 Stunden. Durchgezogen für einen Deploy (mit kurzem Commit), gestrichelt für einen Neustart.
- **Tage:** unter dem Verlauf zusätzlich Menschen und Bots pro Tag (Entscheid Marc, 09.12.2026).
- **Achse:** runde Zwischenschritte (1, 2, 2.5 oder 5 mal eine Zehnerpotenz, etwa vier) als gestrichelte Linien mit Beschriftung.
- Die Zahlen sind höchstens eine Minute alt (Flush).
- **Übersicht `/admin`:** Admins sehen im Abschnitt «Plattform» den Verkehr der letzten 60 Minuten und der letzten 24 Stunden mit Markern (Entscheid Marc, 09.12.2026).
- Eine Exception zählt einmal: Die erneute Ausführung durch den Exception Handler (`/error`) zählt nicht. Scheitert der Eintrag in `AppStarts`, startet die App trotzdem (nur Warnung im Log).

## Kosten und Speicher

- Minuten: höchstens 2'880 Rows (48 Stunden), der Flush löscht ältere.
- Stunden: 24 Rows pro Tag, dazu die Herkünfte pro Stunde (meist wenige). Wenige MB pro Jahr.
- Last: drei `MERGE` und ein `DELETE` mehr im selben Round Trip pro Minute. Keine neue Ressource.

## Später: Gate im Deploy

Die Fehlerquote nach einem Deploy könnte den Deploy prüfen: `deploy.yml` fragt nach dem Start einige Minuten lang die Quote ab und meldet einen Fehler, wenn sie steigt. Dafür braucht es einen Endpunkt ohne Login (nur die Quote, mit Token). Noch nicht umgesetzt.

## Specs

Nachgezogen: `specs/datastructure.md` («Analyse»), `specs/cms.md` («Analyse»), `specs/infrastructure.md` («Analyse»), ADR-014 (Nachtrag).

## Neuigkeit

Keine: Besucher sehen nichts davon.
