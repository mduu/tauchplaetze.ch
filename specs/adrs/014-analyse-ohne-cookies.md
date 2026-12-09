# ADR-014: Analyse ohne Cookies mit eigenen Tagessummen

## Status

**Akzeptiert** (09.12.2026, Entscheid Marc)

## Kontext

- Admins wollen verstehen, wie die Seite genutzt wird: Besucher, Herkunft, Geräte, beliebte Plätze, Sprachen, Bots und kaputte Links (Story 011).
- Die Seite setzt keine Tracking- oder Werbe-Cookies und hat kein Cookie-Banner. Das soll so bleiben.
- Daten über Besucher sollen nicht bei Dritten liegen.
- Bots führen kein JavaScript aus. Ein Skript im Browser sieht sie nicht. Gerade die Bots (Suchmaschinen, KI-Crawler) sind aber eine Frage.
- Prod nutzt Azure SQL Basic mit 2 GB (5 DTU). Am 09.12.2026 belegt: 116 MB. Die Last muss klein bleiben.

## Entscheidung

Wir entscheiden uns für **eigene Tagessummen in Azure SQL, gezählt auf dem Server, Besucher über einen Hash mit täglich wechselndem Salz**.

- Eine Middleware sieht jede GET-Anfrage nach einer öffentlichen HTML-Seite, auch Treffer aus dem Output Cache.
- Der Core zählt im Arbeitsspeicher und schreibt etwa jede Minute Tagessummen (Upsert, Zähler addieren).
- Besucher: SHA-256 aus Salz, Client (IP-Adresse) und User-Agent, nur im Arbeitsspeicher. Das Salz entsteht jeden Schweizer Kalendertag neu und zufällig. IP, User-Agent, Hash und Salz werden nie gespeichert und nie geloggt.
- Gespeichert werden nur Summen pro Tag. Rohdaten gibt es keine.
- Anfragen mit 404 sind nie Seitenaufrufe (Entscheid Marc, 09.12.2026). Menschen mit 404 zählen pro Pfad, höchstens 200 Pfade pro Tag. Bots mit 404 zählen nur als ein Tageszähler, ohne Pfad. Typische Adressen von Scannern (`.php`, `.env`, `wp-` …) zählen dort auch mit dem User-Agent eines Browsers.

## Optionen

### Option A: Cookie mit Einwilligung

**Beschreibung:** Ein Analyse-Werkzeug mit Cookie und einem Banner für die Einwilligung.

**Vorteile:**
- Wiederkehrende Besucher über Tage erkennbar.
- Fertige Werkzeuge mit vielen Auswertungen.

**Nachteile:**
- Ein Banner stört jeden Besuch. Viele lehnen ab, die Zahlen sind dann lückenhaft.
- Bots fehlen ganz.
- Widerspricht dem Satz «keine Tracking-Cookies» im Datenschutz.

### Option B: Werkzeug eines Dritten ohne Cookies (etwa GoatCounter, Plausible)

**Beschreibung:** Ein Skript im Browser meldet Aufrufe an einen fremden Dienst, ohne Cookie.

**Vorteile:**
- Kein eigener Code für Zählung und Auswertung.
- Schöne Auswertung.

**Nachteile:**
- Daten über Besucher liegen bei einem Dritten. Der Datenschutz muss ihn nennen.
- Bots fehlen, weil sie kein JavaScript ausführen.
- Kosten oder Abhängigkeit von einem Gratisangebot.
- Ein zusätzliches Skript auf jeder Seite.

### Option C: Eigene Tagessummen mit Tages-Hash (gewählt)

**Beschreibung:** Siehe «Entscheidung».

**Vorteile:**
- Kein Cookie, kein Banner, keine Daten bei Dritten.
- Bots sind sichtbar, pro Name.
- Kein Skript im Browser. Die Seiten bleiben gleich schnell.
- Wenig Speicher: etwa 1'000 Rows pro Tag, rund 55 MB pro Jahr. Die Grenzen erlauben höchstens etwa 5'500 Rows pro Tag (5'000 Seiten, 300 Herkünfte, 200 Pfade), rund 300 MB pro Jahr.

**Nachteile:**
- Eigener Code für Zählung und Auswertung.
- Besucher sind nur pro Tag eindeutig. Über mehrere Tage ist die Zahl eine Summe.
- Nach einem Neustart entsteht ein neues Salz. Derselbe Besucher zählt dann am selben Tag doppelt.
- Geht der Prozess ohne Flush zu Ende, fehlen höchstens die Zahlen einer Minute.
- Scheitert der Flush 15-mal in Folge (etwa 15 Minuten), verwirft er seinen Batch. Sonst blockierte ein Batch, den SQL nie annimmt, die Analyse für immer.
- Bricht die Verbindung erst nach dem `COMMIT` ab, schreibt der nächste Flush denselben Batch noch einmal. Die Zahlen dieser Minute zählen dann doppelt.

## Konsequenzen

### Positive Auswirkungen

- Admins sehen auf `/admin/plattform/analyse` Besucher, Herkunft, Geräte, Plätze, Seiten, Sprachen, Bots und 404-Adressen (`cms.md`, «Analyse»).
- Der Datenschutz bleibt einfach: ein Satz im Abschnitt «Besuch».

### Negative Auswirkungen / Risiken

- Liefert später ein CDN (Cloudflare) HTML aus seinem Cache, sieht die App diese Aufrufe nicht mehr. Dann muss die Zählung angepasst werden (`infrastructure.md`, «Analyse»).
- Bots mit dem User-Agent eines Browsers zählen als Menschen.
- Bei mehreren Instanzen hat jede ihr eigenes Salz. Ein Besucher auf zwei Instanzen zählt doppelt. Heute läuft eine Instanz.
- Wird der Speicher knapp, fassen wir ältere Tage zu Monaten zusammen.

## Nachtrag 09.12.2026: Minuten, Stunden und Fehlerquote (Story 012)

Neben den Tagessummen speichert die App Summen pro Stunde (unbegrenzt) und pro Minute (48 Stunden), dazu die Fehlerquote aller Antworten und die Starts der App mit Commit. Das Prinzip bleibt: nur Summen, keine Rohdaten. Admins sehen so den Effekt eines Posts und ob ein Deploy Fehler bringt.

## Referenzen

- Story 011, «Analyse»
- Story 012
- `datastructure.md`, «Analyse»
- `infrastructure.md`, «Analyse»
