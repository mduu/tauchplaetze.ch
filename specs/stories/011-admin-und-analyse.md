# Story 011: Ein Admin-Bereich und Analyse der Nutzung

**Status:** ✅ umgesetzt (09.12.2026)

## Ziel

1. **Ein Admin-Bereich:** Die Plattform (`/platform`) gehört in `/admin`. Admins sehen sie als eigene Gruppe in der Navigation, Moderatoren sehen sie nicht.
2. **Analyse:** Admins verstehen, wie die Seite genutzt wird, um sie gezielt weiterzuentwickeln. Ohne Tracking-Cookies, ohne Banner, ohne Daten bei Dritten.

## Ein Admin-Bereich (Entscheid Marc, 09.12.2026)

- Die Seiten der Plattform liegen unter `/admin/plattform/…` im `AdminLayout`. Die Navigation zeigt für Admins die Gruppe «Plattform» (Übersicht, Konten, Prognose, Jobs, Queues, Inhalt, Analyse).
- Alte Adressen unter `/platform/…` leiten dauerhaft um. Endpunkte ohne Seite (etwa der Export des Inhalts, ADR-011) behalten ihren Pfad.

## Analyse (Entscheid Marc, 09.12.2026)

### Was gezählt wird

Pro Tag, nur Summen:

| Auswertung | Inhalt |
|---|---|
| Besucher | eindeutige Besucher pro Tag (Tages-Hash, siehe unten) und Seitenaufrufe |
| Herkunft | Einstieg pro Besuch: Google, Bing, DuckDuckGo, andere Suche, Instagram, Facebook, andere Website (Domain), direkt. `utm_source` hat Vorrang. |
| Geräte | Handy, Tablet, Desktop (aus dem User-Agent) |
| Tauchplätze | Aufrufe pro Platz und Tag, als Rangliste und Verlauf |
| Seiten | Aufrufe der übrigen Seiten pro Art (Startseite, Verzeichnis, Gewässer, Echolot, Über …) und Sprache |
| Bots | Anfragen von Bots, pro Bot (Googlebot, Bingbot, GPTBot, ClaudeBot …), getrennt von Menschen |
| Nicht gefunden | Adressen mit 404 von Menschen, damit kaputte Links auffallen. Bots mit 404 nur als eine Zahl pro Tag |
| Sprachen | Aufrufe pro Sprache der Seite |

### Wie gezählt wird

- **Auf dem Server, nicht im Browser:** Eine Middleware sieht jede Anfrage nach einer öffentlichen Seite (GET, HTML). Bots führen kein JavaScript aus, darum sieht nur der Server sie. Nicht gezählt: Admin, Konto, statische Dateien, Endpunkte, Health Checks und eingeloggte Admins auf öffentlichen Seiten (Entscheid Marc, 09.12.2026).
- **Besucher ohne Cookie:** Aus IP-Adresse, User-Agent und einem Salz, das jeden Tag neu und zufällig entsteht, bildet die App im Arbeitsspeicher einen Hash. Er zählt einen Besucher pro Tag. IP, User-Agent, Hash und Salz werden nie gespeichert. Über Tage lässt sich niemand wiedererkennen. Nach einem Neustart entsteht ein neues Salz, dann zählt derselbe Besucher am selben Tag doppelt (selten, in Kauf genommen).
- **Bots:** Erkennung über den User-Agent (Liste bekannter Bots, Wörter wie `bot`, `crawler`, `spider`, kein User-Agent).
- **404 ist nie ein Seitenaufruf** (Entscheid Marc, 09.12.2026), weder bei Menschen noch bei Bots. Menschen mit 404 zählen unter «Nicht gefunden» pro Pfad. Bots mit 404 (erfundene Adressen wie `/wp-login.php`) erscheinen nirgends einzeln. Sie erhöhen nur den Tageszähler «Bots auf unbekannten Adressen». Bots auf Seiten mit 200 zählen pro Bot. Typische Adressen von Scannern (`.php`, `.env`, `/.git`, `wp-` …) zählen auch mit dem User-Agent eines Browsers wie ein Bot mit 404.
- **Speicher:** Die App sammelt im Arbeitsspeicher und schreibt etwa jede Minute Tagessummen in Azure SQL (Upsert, Zähler addieren). Geht ein Neustart dazwischen, fehlen höchstens die Zahlen einer Minute. Scheitert das Schreiben 15-mal in Folge (etwa 15 Minuten), fällt der betroffene Batch weg.
- **Aufbewahrung:** Summen bleiben. Rohdaten gibt es keine.
- **Grenzen gegen Wachstum:** Bots probieren viele erfundene Adressen (`/wp-login.php` …). Darum zählt «Nicht gefunden» nur Menschen, höchstens 200 Adressen pro Tag, Pfad auf 200 Zeichen gekürzt, klein geschrieben, ohne Leerzeichen am Ende, ohne Query. Unbekannte Bots landen gemeinsam unter «andere». Andere Websites als Herkunft: nur die Domain. Pro Tag zählen höchstens 5'000 verschiedene Seiten und 300 Herkünfte einzeln, weitere landen unter «andere». Nach 200'000 Besuchern zählt der Tag keine neuen Besucher mehr.
- **Ab dem Deploy:** Frühere Daten gibt es nicht.
- **Achtung Cache:** Kommt später ein CDN vor die App (Cloudflare) und liefert es HTML aus seinem Cache, sieht die App diese Aufrufe nicht mehr. Dann die Zählung anpassen.

### Auswertung

Seite «Analyse» unter `/admin/plattform/analyse`, nur für Admins. Zeitraum 7, 30 oder 90 Tage. Kennzahlen (Besucher, Aufrufe, Anteil Handy, Anteil Bots), Verlauf der Besucher, Herkunft, Geräte, meistbesuchte Plätze mit Verlauf, Seiten, Sprachen, Bots, 404-Adressen.

### Datenschutz

Abschnitt «Besuch» in vier Sprachen: Die Seite zählt Aufrufe ohne Cookie. Für die Zahl der Besucher pro Tag bildet sie im Arbeitsspeicher einen Hash aus IP-Adresse, Browser und einem täglich wechselnden Zufallswert. Gespeichert werden nur Summen pro Tag.

## Kosten und Speicher

- Prod nutzt Azure SQL Basic mit 2 GB. Belegt am 09.12.2026: 116 MB.
- Schätzung: etwa 1'000 Zeilen pro Tag (meist Plätze), rund 150 KB pro Tag, etwa 55 MB pro Jahr. Die Grenzen erlauben höchstens etwa 5'500 Zeilen pro Tag, rund 300 MB pro Jahr. Damit reicht der Platz viele Jahre. Wird es eng, fassen wir ältere Tage zu Monaten zusammen.
- Last: ein Upsert pro Minute mit wenigen Zeilen, für 5 DTU kein Thema.

## Specs

Nachziehen: `specs/datastructure.md` (Tabellen), `specs/cms.md` (Admin-Bereich), `specs/infrastructure.md` (Datenschutz, Speicher), ADR zur Analyse ohne Cookies.

## Umsetzung (09.12.2026)

- Core-Slice `Analytics`: `UsageCollector` (Zählung im Arbeitsspeicher, Tages-Hash), Commands `RecordPageRequest` und `FlushUsage`, Query `GetUsageReport`. Erkennung von Seite, Bot, Gerät und Herkunft in eigenen Klassen. Die Pfadsegmente kommen aus `PublicPaths`.
- Web: Middleware `UsageCounting`, Worker `UsageFlushWorker`, Seite `/admin/plattform/analyse` mit Kachel auf der Übersicht.
- Tabellen `UsageDays`, `UsagePages`, `UsageSources`, `UsageDevices`, `UsageBots`, `UsageNotFound` (Migration `UsageAnalytics`).
- Abweichungen: Besucher, Herkunft und Gerät zählen nur bei einer Seite mit 200, nicht bei einem 404. Die Gewässer-Übersicht ist eine eigene Art (`WaterBodies`). Der Flush meldet sich nicht bei «Jobs». Der Header `Accept-Language` zählt nicht, die Sprache kommt aus dem Pfad.

## Neuigkeit

Keine: Besucher sehen nichts davon (ausser dem Satz im Datenschutz).
