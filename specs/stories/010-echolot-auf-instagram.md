# Story 010: Echolot auf Instagram

**Status:** ✅ umgesetzt (05.12.2026). Für die Screenshots braucht die CI noch die Rolle auf dem Container `social` (`doc/go-live.md`).

## Ziel

Was im Echolot neu ist, erscheint auch auf Instagram: neue Funktionen und neu beschriebene Plätze. Der Job erstellt die Posts selbst, ohne Handarbeit. Baut auf Story 009 auf (Konto, Token, Reservierung, Bilder).

Vor der Umsetzung entstanden Skizzen im Artifact zu Story 009 (Boards «Echolot»). Die Beschreibung unten gilt.

## Inhalte

- **Neue Funktion:** ein Eintrag aus `news.json` mit Titel und Text auf Deutsch. Mit Screenshot der Funktion, wenn es einen gibt, sonst nur Titel und Text.
- **Neu beschriebener Platz:** ein Platz mit erster Beschreibung (`FirstDescribedAt`), ein Platz pro Post. Eine Plakette «Neuer Tauchplatz beschrieben» macht das Thema auf einen Blick klar.
- Beides als Feed-Post (1080 × 1350). Eine Neuigkeit soll im Profil stehen bleiben.

## Termin und Reihenfolge (Entscheid Marc, 05.12.2026)

- Eigener Termin um **19:00**, nur für Meldungen ohne Bezug zum Tag. Der Job `Instagram` läuft neu um 07:00, 13:30 und 19:00. Vor 18:00 postet er Story und Ausblick, ab 18:00 nur das Echolot. «Jetzt posten» folgt derselben Regel.
- **Höchstens ein Post pro Abend.** Die übrigen Einträge warten als Warteschlange auf die nächsten Abende. Fünf an einem Tag beschriebene Plätze reichen so für fünf Abende.
- **Reihenfolge:** zuerst neue Funktionen, dann neu beschriebene Plätze und Füllstationen (Story 016) gemeinsam, je die ältesten zuerst.
- **Nur Neues:**
  - Funktionen: nur Einträge mit `id` in `news.json`. Ab dem 05.12.2026 bekommt jeder Eintrag eine `id` (Regeltest). Ältere Einträge ohne `id` erscheinen nie, ausser man ergänzt sie von Hand. `"instagram": false` lässt einen Eintrag aus.
  - Plätze: nur mit erster Beschreibung ab dem 05.12.2026.
  - Was älter als 60 Tage ist, fällt aus der Warteschlange.
- **Nie doppelt:** wie Story 009. Der Job reserviert den Post in `SocialPosts` (Art `Echolot`, unique pro Tag) mit dem Gegenstand (`Subject`: `news:{id}`, `site:{id}` oder `station:{id}`, unique). Scheitert die Vorbereitung, gibt er die Reservierung frei, und der nächste Abend holt den Post nach.

## Bilder

Farben und Schriften wie Story 009. Oben rechts Bögen wie die Pings eines Sonars (Akzentfarbe), als Zeichen fürs Echolot.

- **Funktion:**
  - Label «Echolot · Neu auf tauchplaetze.ch · {Datum}», Titel gross.
  - Ohne Screenshot: Text auf einer Karte. Mit Screenshot: Bild der Funktion, darunter der Text.
  - Unten «tauchplaetze.ch» und «Ausprobieren · Link im Profil».
- **Platz:**
  - Oben das Titelbild (nur mit `ChannelsAllowed`, sonst Fläche ohne Foto), darauf die Plakette, Label «Echolot · {Datum}», Name, Ort und See.
  - Darunter der erste Satz der Beschreibung unter Wasser und Chips mit dem, was dokumentiert ist: maximale Tiefe, Einstiege, Tauchskizze, Anfahrt.
  - Unten «tauchplaetze.ch» und «Zum Platz · Link im Profil».
- **Bildtext:** Titel und Text bzw. Name, Ort und See, «Link im Profil» und wenige Hashtags.
- Alle Texte aus `ForecastStrings` (Keys `Social_*`) in vier Sprachen.

## Screenshot

Auf dem Server läuft kein Browser (Story 009). Den Screenshot macht die CI nach dem Deployment:

- Ein Eintrag in `news.json` nennt optional `screenshot` mit `path` (Seite ohne Host, etwa `/de/tauchplaetze/…`), `selector` (Bereich), `click` (vorher anklicken), `ready` (erst aufnehmen, wenn dieses Element da ist), `center` (nur die Mitte des Bereichs im Format des Posts, etwa bei einer hohen Karte) und `width` (Breite der Seite in Pixeln, sonst Handybreite, etwa für einen See im Querformat). Knöpfe und Bedienhinweis der 3D-Ansicht blendet die Aufnahme aus. Mit Screenshot haben Titel und Text im Bild je zwei Zeilen Platz. Alles ausser `path` ist optional.
- Für die 3D-Ansicht: `click` auf den Sticker (`[data-3d-open]`), `ready` auf die versteckte Ladeanzeige (`[data-3d-status][hidden]`), `selector` auf den Block (`[data-3d-stage]`). Chromium zeichnet WebGL dabei mit SwiftShader, ohne Grafikkarte. Scheitert die 3D-Ansicht, bleibt der Sticker verborgen oder die Ladeanzeige sichtbar: Dann gibt es kein Bild statt eines leeren.
- Nach dem Rauchtest sucht `deploy.yml` die Einträge ohne Bild. Der Job `screenshots` öffnet jede solche Seite mit Playwright (Version mit Lockfile in `.github/scripts/screenshots`) in Handybreite. Er führt npm-Pakete aus und hat darum keinen Zugang zu Azure. Der Job `screenshots-upload` nimmt nur erwartete Namen mit einem PNG an und legt sie als `social/news/{id}.png` ab. Ein vorhandenes Bild bleibt.
- Die beiden Jobs brechen den Deploy nie ab und dauern je höchstens 10 Minuten. Scheitert ein Screenshot, versucht der Job `screenshots` die übrigen trotzdem. Fehlt das Bild, nimmt der Instagram-Job die Variante ohne Screenshot.
- Rechte: Der GitHub-Service-Principal braucht «Storage Blob Data Contributor» auf dem Container `social` (von Hand, `doc/go-live.md`).
- Die Bilder unter `news/` löscht der Job nicht nach 14 Tagen wie die übrigen Bilder.

## 3D-Einträge (Entscheid Marc, 05.12.2026)

Die vier Einträge zur 3D-Ansicht vom 28.11. bis 02.12.2026 erscheinen nicht auf Instagram (`"instagram": false`). Die Funktion lief dort schon als Video. Für die 3D-Ansicht kann der Screenshot vorher klicken und warten (`click`, `ready`, siehe oben).

## Specs

Nachgezogen: `specs/datastructure.md` (`SocialPosts`), `specs/infrastructure.md` (Job, CI, Rolle), `doc/go-live.md` (Rolle), `specs/cms.md` (Job).

## Neuigkeit

Keine: Die Website ändert sich nicht. Die Posts erscheinen nur auf Instagram.
