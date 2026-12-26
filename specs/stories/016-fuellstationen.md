# Story 016: Füllstationen

**Status:** 👷‍♂️ in Arbeit, Etappe 1. Aus dem Backlog übernommen am 20.12.2026. Offene Entscheide: siehe «Offene Punkte».

## Ziel

Taucherinnen und Taucher finden die Füllstationen der Schweiz auf einer eigenen Seite. Eine Füllstation ist jede Anlage, an der man Flaschen füllen lassen oder selbst füllen kann: im Tauchshop, beim Club oder bei einem anderen Betreiber wie dem Wassersportzentrum Zürich-Tiefenbrunnen, im Haus oder als Aussenfüllanlage. Pro Station sehen sie, welche Gase es gibt, was das Füllen kostet, wann die Station offen ist und wie man hinkommt. Die Platzseite zeigt die nächste Füllstation (`features.md`, Phase 1).

Füllstationen erscheinen kostenlos und ohne Hervorhebung (`vision.md`, «Finanzierung»).

## Umfang

### Seite «Füllstationen»

- Eigener Punkt «Füllstationen» im Kopf, wie «Tauchplätze» (Entscheid Marc, 22.12.2026). Adressen: `/de/fuellstationen`, `/en/filling-stations`, `/fr/stations-de-gonflage`, `/it/stazioni-di-ricarica`. Eintrag in der Sitemap (`seo.md`).
- Nicht nach Seen gegliedert. Eine Karte der Schweiz mit allen Stationen und daneben die Liste, wie im Verzeichnis (Desktop nebeneinander, schmal per Umschalter «Liste | Karte»).
- **Filter**, als GET-Formular wie im Verzeichnis (Static SSR, Output Cache):
  - Region: die Grossregionen des BFS, wie in der Gewässer-Übersicht.
  - Gas: Luft, Nitrox, Trimix, Sauerstoff, Argon. Mehrere gelten zusammen.
  - Zugang: «für alle», «für Mitglieder», «unbekannt». Ohne Auswahl erscheinen alle.
  - Betreiber: Shop, Club, anderer. Dazu der Chip «Aussenfüllanlage». Ohne Auswahl erscheinen alle.
- Alle Füllstationen stehen in derselben Liste und auf derselben Karte, unabhängig von Betreiber und Aussenfüllanlage.
  - «In meiner Nähe»: wie im Verzeichnis, die Liste sortiert dann nach Distanz.
- **Sortierung:** alphabetisch, mit Standort nach Distanz. Keine Reihenfolge nach Bezahlung oder Partnerschaft.
- **Liste:** Name, Ort, Betreiber, «Aussenfüllanlage» (falls vorhanden), Zugang, Gase als Chips, «Füllen heute möglich», falls die Öffnungszeiten der Füllanlage das sagen.

### Seite pro Füllstation

Adresse `/de/fuellstationen/{slug}` (übrige Sprachen entsprechend).

- **Gase und Preise:** pro Gas verfügbar ja oder nein, Preis als Text (zum Beispiel «CHF 8.– pro Flasche bis 12 l» oder «CHF –.25 pro Liter O₂»), dazu ein Link auf die Preisliste der Station. Die Preise hängen vom Gas und oft von der Flaschengrösse ab. Ein festes Preismodell passt nicht für alle Stationen.
- **Voraussetzungen:** zum Beispiel «Nitrox nur mit Brevet» oder «Flaschen mit gültiger Prüfung». Text der Station, wir legen keine Regel fest.
- **Betreiber:** Shop, Club oder anderer (zum Beispiel ein Wassersportzentrum). Entscheid Marc, 21.12.2026. Gemeinden betreiben keine Füllanlagen. Tauchbasen wie im Ausland gibt es in der Schweiz nicht: Die Gewässer sind öffentlich zugänglich und keiner Basis unterstellt.
- **Aussenfüllanlage:** ja oder nein, unabhängig vom Betreiber. Beispiele: Shop ohne Aussenfüllanlage; Shop mit Aussenfüllanlage; Club mit Aussenfüllanlage (Tauchclub Solothurn); anderer Betreiber mit Aussenfüllanlage (WZT).
- **Öffnungszeiten der Füllanlage:** Text, dazu optional «rund um die Uhr» oder «nach Absprache». Für die Liste und die Platzseite zählen diese Zeiten.
- **Öffnungszeiten des Shops:** nur bei einem Shop, eigener Text. Eine Aussenfüllanlage hat oft andere Zeiten als der Shop.
- **Zugang:** «für alle», «für Mitglieder» oder «unbekannt».
  - **Für Mitglieder:** Hinweis «Füllen nur für Mitglieder», dazu der Link auf die Website des Clubs, um Mitglied zu werden. So sehen Besucher, wo sich eine Mitgliedschaft fürs Füllen lohnt.
  - **Unbekannt:** steht am Schluss unter «Noch nicht erfasst», zusammen mit den übrigen fehlenden Angaben und dem Link «Ergänzen» in den Bearbeiten-Modus (Entscheid Marc, 24.12.2026).
- **Zugang zur Anlage:** zum Beispiel Karte, Code, Abo, Einführung nötig, und wie man bezahlt. Text der Station.
- **Anleitung:** für Stationen mit Selbstbedienung, mit Bildern.
- **Anfahrt und Parkplatz:** Text und Bilder, Koordinate, Links zu Google Maps und Apple Karten, wie in der Kachel «Anfahrt» der Platzseite (`ux.md`, «Tauchplatzseite»).
- **Bilder:** Galerie wie bei den Plätzen (Station, Preisliste, Anleitung, Anfahrt). Das Titelbild steht als Hero über die ganze Breite über dem Kopf, darunter bleiben Titel und Karte nebeneinander. Die weiteren Bilder stehen als Galerie unter dem Inhalt in der linken Spalte. Ohne Bilder entfällt der Hero (Entscheid Marc, 23.12.2026).
- **Kontakt:** Website und ein Link zur Kontaktseite. Hat der Betreiber keine, stattdessen E-Mail oder Telefon, aber nur Angaben, die er selbst veröffentlicht: Wer sie erfasst, bestätigt das. E-Mail und Telefon erscheinen erst nach einem Klick. Sie stehen nicht im Quelltext der Seite, nicht in den strukturierten Daten und nicht in den öffentlichen Versionen. Der Abgleich übernimmt kein Telefon des SUSV mehr. Nummern, die er vor dem 25.12.2026 übernommen hat, bleiben ohne Bestätigung und erscheinen ebenfalls erst auf Klick. Keine Personennamen (Entscheid Marc, 25.12.2026). Verlangt ein Betreiber die Löschung, entfernt die Moderation die Angabe und schwärzt die alten Versionen. Das Wiederherstellen einer Version ändert die Kontaktangaben nicht. Auch die Freigabe eines älteren Vorschlags bringt eine entfernte Angabe nicht zurück: Kontaktangaben, die der Vorschlag nicht geändert hat, bleiben auf dem Stand der Station.
- **Stand:** Unter den Öffnungszeiten steht einmal das Datum der letzten Prüfung, es gilt für Preise und Zeiten (Entscheid Marc, 23.12.2026). Ist es älter als 12 Monate, steht dort «Stand älter als ein Jahr, bitte bei der Station prüfen».

### Platzseite

Kachel «Nächste Füllstation» unter «Praktisch» (`ux.md`): Name, Distanz in Luftlinie, die Gase als Chips, Link auf die Seite der Station. Liegen mehrere Stationen im Umkreis von 10 km, zeigt die Kachel die zwei nächsten. Fehlt eine Station im Umkreis von 10 km, steht dort «Keine Füllstation im Umkreis von 10 km» mit Link auf die Seite «Füllstationen», sortiert nach Distanz zum Platz.

### Redaktion

- Füllstationen haben Versionen und Freigabe genau wie die Plätze (`cms.md`): dieselben Rollen, dieselbe Moderation, dieselbe Liste der Versionen mit Wiederherstellen. Kein eigener Ablauf für Stationen (Entscheid Marc, 23.12.2026).
- **Neue Füllstation vorschlagen:** wie «Neuer Platz» (`ux.md`). Pflicht sind Name, Betreiber und Koordinate per Klick in die Karte. Alle anderen Felder sind optional. Link auf der Seite «Füllstationen» und in der Kachel der Platzseite.
- **Bestehende Füllstation bearbeiten:** wie der Bearbeiten-Modus der Plätze (`ux.md`). Jedes Konto kann jedes Feld ändern. Die Moderation gibt frei, die Station zeigt bis dahin den freigegebenen Stand.
- Ein Shop schlägt die Änderungen an seiner Station mit einem normalen Konto vor. Es gibt keine eigene Rolle für Shops.
- «Angaben stimmen nicht mehr»: Mit Konto führt der Link in den Bearbeiten-Modus, ohne Konto aufs Kontaktformular (Entscheid Marc, 23.12.2026). Die Meldungen (Slice `Reports`) sind Beobachtungen nach einem Tauchgang und passen dafür nicht.
- Kein eigener Editor im CMS: Auch die Moderation bearbeitet Stationen im Bearbeiten-Modus der Website (Entscheid Marc, 23.12.2026).
- Das Datum der Prüfung (`CheckedAt`) setzt nur das Häkchen «Preise und Zeiten geprüft», nicht jede Freigabe (Entscheid Marc, 23.12.2026).
- Der Slug einer Station bleibt fest, auch nach einem neuen Namen. Er ist nicht Teil der Version (Entscheid Marc, 23.12.2026).
- Eine Version ohne Person zeigt ihre Herkunft: «SUSV» oder «Erstbestand».
- Aufgenommen werden auch Füllanlagen nur für Mitglieder (Entscheid Marc, 20.12.2026). Anders als ein Club-Hausplatz sagt eine Füllanlage für Mitglieder etwas Nützliches: Hier kann man füllen, wenn man Mitglied wird.
- **Öffnungszeiten in fester Form** (Entscheid Marc, 23.12.2026), damit «Jetzt offen» und «Heute bis 18:30» möglich werden:
  - Wochenplan: je Wochentag null bis mehrere Zeitfenster, getrennt für Füllanlage und Shop.
  - Kennzeichen «rund um die Uhr», etwa für Aussenfüllanlagen mit Automat.
  - Ausnahmen mit Datum von–bis: Saison, Betriebsferien, Feiertage, geschlossen oder mit anderen Zeiten.
  - Die Bemerkung als Text bleibt für alles, was nicht in die feste Form passt («nach Absprache»).
  - Der Core rechnet aus Plan und Ausnahmen die Zeiten der nächsten acht Tage. Ob gerade offen ist, rechnet der Browser in Schweizer Zeit (`opening-hours.js`), weil die Seite bis zu einer Stunde im Output Cache liegt. Ohne Plan zeigt die Seite nur den Text und keine Aussage zu «offen».
  - Eine Ausnahme gilt an jedem ihrer Tage gleich und nur einmal. Eine Saison mit eigenem Wochenplan steht als Bemerkung im Text.
  - Feiertage kennt der Plan nur als Ausnahme. Unter dem Wochenplan steht «An Feiertagen können andere Zeiten gelten».
  - Die Redaktion überträgt den Text aus Etappe 1 nach und nach. Etappe 4 schlägt die feste Form direkt vor.
- Ist der Zugang nicht bekannt, gilt «unbekannt». Die Redaktion ergänzt ihn nach und nach. Die Moderation sieht eine Liste der Stationen mit Zugang «unbekannt».

## Herkunft der Daten

Frage aus dem Backlog: Woher kommen die Stationen, ohne dass wir alle einzeln recherchieren?

### SUSV als Hauptquelle

Der SUSV führt eine «Übersicht der Füllstationen in der Schweiz» mit Karte (`/de/tauchen/fuellstationen/`, FR `/fr/plongee/stations-de-gonflage/`, IT `/it/immersione/stazioni-di-riempimento/`). Die Karte lädt ihre Einträge über dieselbe Schnittstelle wie der Import der Einschränkungen (`stories/002-susv-import-und-moderation.md`, «Endpunkt»).

Abruf vom 20.12.2026:

| Filter | Bedeutung (Tag) | Einträge |
|---|---|---|
| 15726 | alle Füllstationen | 52 |
| 24292 | «Öffentliche Füllanlage» | 13 |
| 24290 | «Füllanlage für Mitglieder» | 8 |

- Alle 52 Einträge haben eine Koordinate, 46 eine Website. 31 sind als «Club/Verein» markiert, 17 als «Supporter» (meist Shops).
- 31 Einträge sind weder als öffentlich noch als nur für Mitglieder markiert. Sie bekommen den Zugang «unbekannt».
- Die meisten Einträge sind Clubs und Shops mit Name, Ort und Website. Nur 4 haben einen Text zur Füllstation mit Gasen und Zugang, darunter die Aussenfüllanlagen am Wassersportzentrum Zürich-Tiefenbrunnen (WZT) und beim Tauchclub Solothurn. Die Füllanlage im Verzascatal steht als Eintrag des Clubs vor Ort darin.
- Preise und Öffnungszeiten fehlen fast überall. Die Einträge verweisen auf die Website der Station.

Damit gilt:

- **Erstbestand aus dem SUSV:** Ein Job übernimmt alle Einträge. Betreiber aus dem Tag: «Club/Verein» wird Club, «Supporter» ohne «Club/Verein» wird Shop, sonst anderer. Aussenfüllanlage nur, wenn der Text sie nennt, sonst nein bis zur Durchsicht. Zugang aus dem Tag: «Öffentliche Füllanlage» wird «für alle», «Füllanlage für Mitglieder» wird «für Mitglieder», ohne Tag «unbekannt».
- **Kennzeichnung:** Jede Station aus dem SUSV trägt den Vermerk des SUSV wie die übrigen Daten des SUSV (Stories 003 und 004): das Signet mit «Angaben des SUSV» und den Link «Mehr beim SUSV» auf die Seite des Eintrags bei susv.ch (`DetailUrl`), in der Sprache der Seite, sonst auf Deutsch, in einem neuen Tab. Der Vermerk steht auf der Seite der Station, in der Liste als Signet neben dem Namen und in der Kachel der Platzseite.
- **Wortlaut nach Herkunft** (Entscheid Marc, 20.12.2026): Der Vermerk zeigt, was noch vom SUSV stammt.
  - Name, Ort, Website und Zugang wie vom SUSV geliefert: «Angaben des SUSV».
  - Die Redaktion hat eines dieser Felder geändert: «Grundlage: SUSV», weiter mit Link auf den Eintrag.
  - Der Core vergleicht dafür die Felder mit dem letzten Stand des SUSV. Kein Ermessen nötig.
- **Vermerk entfernen:** nur `Admin`, nicht `Moderator`. Häkchen «Vermerk des SUSV entfernen» an der Station, für Fälle, in denen die Station nichts mehr mit dem Eintrag des SUSV gemein hat. Lässt sich zurücknehmen. Die Änderung steht mit Konto und Zeit in den Versionen. Der Core prüft die Rolle selbst.
- **Ergänzte Angaben:** Gase, Preise, Öffnungszeiten und Anleitung kommen nicht vom SUSV. Sie stehen ohne Vermerk des SUSV, mit dem eigenen Datum der Prüfung.
- **Zusage:** Der SUSV erlaubt die Nutzung seiner Daten. Das gilt auch für die Füllstationen, und wir nutzen sie (Entscheid Marc, 20.12.2026).
- **Abgleich:** Neue Einträge des SUSV erscheinen in der Moderation zur Bestätigung, wie bei den Einschränkungen. Ändert der SUSV ein Feld, das die Redaktion nicht geändert hat, übernimmt der Abgleich den Wert direkt, sichtbar als Version mit der Herkunft «SUSV» (Entscheid Marc, 23.12.2026). Ein Wert, den die Redaktion geändert hat, bleibt.

### OpenStreetMap als zweite Quelle

OSM gehört zum Erstbestand (Entscheid Marc, 21.12.2026). Abfrage über die Overpass API am 20.12.2026: 30 Objekte mit `shop=scuba_diving` in der Schweiz, davon 21 mit Website und 14 mit Öffnungszeiten.

Abgleich mit dem SUSV (Name und Entfernung, 21.12.2026):

- **Schon beim SUSV:** etwa 7, zum Beispiel 7Oceans, Funny Diving, Dawata, TSK Bern, Tauchsport Uster, Tauchsport Käser (beim SUSV «TSK Zürich»).
- **Nur in OSM:** etwa 23 Shops.
- **Mit Angaben zum Füllen** (Tags `scuba_diving:*_filling` oder `*_fill`, oder im Namen): Plongée.ch (Luft, Nitrox, Sauerstoff, Trimix), Scuba Viva (Luft), Tauchshop Uhland in Horn (Luft, «Füllstation» im Namen), Waterworld (Sauerstoff). Diese sind wichtig: Ihre Gase übernimmt der Import.
- **Luftverbund:** Ein Eintrag heisst «Tauchlädeli; Luftverbund». Der Luftverbund war ein Zusammenschluss einiger Tauchshops und Füllanlagen. Er besteht in dieser Form nicht mehr, seine Karte für die Füllanlagen gilt nicht mehr, und die früheren Mitglieder sind wieder unabhängig (Auskunft Marc, 21.12.2026). Der Import übernimmt den Namen ohne «Luftverbund» und nennt den Verbund nirgends als Zugang.

Regeln für den Import:

- Der Import übernimmt alle Shops aus OSM als Füllstationen mit Betreiber Shop. Name, Koordinate, Adresse, Website, Telefon und Öffnungszeiten (`opening_hours` als Text) kommen mit.
- Gase aus den Tags, wo vorhanden. Sonst «Gase noch nicht erfasst», Zugang «unbekannt». Die Redaktion bearbeitet nach.
- **Doppelte:** Liegt ein Shop aus OSM näher als 1 km bei einem Eintrag des SUSV, schlägt der Import eine Zusammenführung vor. Die Moderation bestätigt sie. Dann trägt die Station beide Quellen (`SusvId` und `OsmId`).
- Quellenangabe «© OpenStreetMap-Mitwirkende, ODbL» auf der Seite der Station (`data-sources.md`, «OpenStreetMap»). Ein Eintrag aus beiden Quellen trägt beide Vermerke.

### Prüfung beim Import

Jeder Eintrag aus SUSV und OSM wird vor der Übernahme geprüft (Entscheid Marc, 21.12.2026). Quellen können veraltet sein: Der Luftverbund steht noch in OSM, obwohl es ihn so nicht mehr gibt.

| Prüfung | Ergebnis |
|---|---|
| **Website erreichbar?** Abruf mit Redirects. Fehler, Domain ohne DNS, Seite einer geparkten oder verkauften Domain. | Fehlt die Website in drei Versuchen an verschiedenen Tagen: veraltet, nicht importieren. Ein einzelner Fehler zählt nicht. |
| **Shop geschlossen?** Claude liest die Startseite und die Seite zum Füllen: «Geschäftsaufgabe», «geschlossen», Weiterleitung auf einen anderen Shop. | Veraltet, nicht importieren. Der Text als Beleg in der Liste der Moderation. |
| **Füllt die Station?** Claude sucht auf der Website Angaben zum Füllen, zu Gasen und Öffnungszeiten. | Gefunden: Gase und Zeiten als Vorschlag. Nicht gefunden: importieren mit «Gase noch nicht erfasst». |
| **Name und Ort passen?** Name und Adresse auf der Website gegen den Eintrag. | Abweichung: Hinweis in der Moderation, Import trotzdem. |
| **Koordinate plausibel?** In der Schweiz oder höchstens 5 km über der Grenze, nicht dieselbe Koordinate wie ein anderer Eintrag mit anderem Namen. | Hinweis in der Moderation. Beispiel: Tec Diving und Tauchclub Solothurn haben beim SUSV dieselbe Koordinate. |
| **OSM-Tags veraltet?** `disused:shop`, `was:shop` oder ein `check_date` älter als 5 Jahre ohne Website. | Veraltet, nicht importieren. |
| **Ohne Website** | Import mit Hinweis «nicht prüfbar». Die Redaktion prüft von Hand. |

- **Veraltete Einträge** stehen in einer Liste der Moderation mit Grund und Datum. Der wöchentliche Abgleich übernimmt sie nicht erneut. Die Moderation kann einen Eintrag trotzdem übernehmen, wenn sie ihn selbst geprüft hat.
- Dieselben Prüfungen laufen im monatlichen Abruf der Websites (siehe «Automatisierung»). Wird eine Station dort veraltet, verbirgt sie der Job nicht selbst: Die Moderation bekommt einen Hinweis und entscheidet.
- Wir melden veraltete Einträge nicht automatisch an SUSV oder OSM. Die Liste der Moderation zeigt aber, was sich bei der Quelle korrigieren liesse.

### Websites der Stationen

Gase, Preise, Öffnungszeiten und Zugang stehen auf der Website der Station. Die Redaktion übernimmt sie beim Erfassen. Danach hält ein Job sie aktuell (siehe «Automatisierung»).

**Entscheid Marc (20.12.2026):** Wir dürfen die Websites der Stationen von Zeit zu Zeit abrufen. Die Angaben sind Werbung für die Füllanlage, die Shops haben daran ein Interesse.

## Automatisierung

Frage aus dem Backlog: Können Jobs neue Stationen, Preisänderungen und andere Änderungen finden?

| Was | Job | Ergebnis |
|---|---|---|
| Neue oder entfernte Stationen | Abgleich mit dem SUSV und OSM einmal pro Woche | Liste in der Moderation: «neu beim SUSV», «neu in OSM», «bei der Quelle entfernt». Keine automatische Übernahme. |
| Preise, Öffnungszeiten, Gase | Abruf der Website (und der verlinkten Preisliste) jeder Station einmal pro Monat | Hat sich die Seite geändert, liest Claude sie und schlägt eine Änderung vor. Die Moderation gibt frei wie bei jedem Vorschlag. Ohne Änderung der Seite setzt der Job nur das Datum der Prüfung. |
| Tote Links | derselbe Abruf | Hinweis in der Moderation bei Fehler in zwei Läufen nacheinander. |
| Alter Stand | keiner | Hinweis auf der Seite nach 12 Monaten ohne Prüfung, dazu eine Liste «zu prüfen» in der Moderation. |

Regeln für den Abruf der Websites:

- Höchstens eine Anfrage pro Sekunde, `User-Agent` mit Kontakt, `robots.txt` beachten (`data-sources.md`, Regeln für Abrufe).
- Der Job vergleicht einen Hash des Texts. Claude liest nur geänderte Seiten. Das hält die Kosten tief.
- Preislisten als PDF liest Claude ebenfalls. Bilder ohne Text übernimmt der Job nicht.
- Claude schlägt nur Werte vor, die auf der Seite stehen. Findet Claude einen Wert nicht, bleibt der alte, mit dem Hinweis «auf der Website nicht gefunden».
- Bittet eine Station, nicht abzurufen, setzt die Moderation «nicht abrufen» an der Station.

## Neuigkeiten und Instagram

**Eingeschaltet** (Entscheid Marc, 25.12.2026, vorher «vorerst nicht» vom 23.12.2026). Füllstationen erscheinen in den Neuigkeiten des Echolots und auf Instagram wie neu beschriebene Plätze (Story 010). Beide nutzen dieselbe Regel (`FillingStationNews`). Die Slices `Echolot` und `Social` dürfen dafür `FillingStations` lesen (Entscheid Marc, 25.12.2026).

- **Neue Füllstation:** nach dem Erstbestand zum ersten Mal öffentlich (`FirstPublishedAt`), ab dem 25.12.2026. Angaben zum Füllen braucht sie nicht.
- **Füllstation neu beschrieben:** Eine bestehende Station bekommt zum ersten Mal Angaben zum Füllen (`FirstDescribedAt`, Regel in `cms.md`, «Erste Beschreibung»). Das gilt auch für den Erstbestand.
- Jede Station erscheint höchstens einmal. Eine neue Station, die später Angaben bekommt, erscheint nicht noch einmal.
- Stationen mit Angaben aus der Zeit vor dem Einschalten erscheinen nicht.
- **Echolot:** pro Tag ein Eintrag «Neues bei 3 Füllstationen» mit Links als Pillen (`ux.md`, «Echolot»).

**Instagram:**

- **Termin:** im Abendslot um 19:00, in derselben Warteschlange wie das Echolot. Höchstens ein Post pro Abend.
- **Reihenfolge:** zuerst neue Funktionen, dann neu beschriebene Plätze und Füllstationen gemeinsam, je die ältesten zuerst.
- **Was nicht zählt:** archivierte Stationen und Entwürfe. Was älter als 60 Tage ist, fällt aus der Warteschlange.
- Stationen nur für Mitglieder erscheinen auch. Sie zeigen, wo sich eine Mitgliedschaft lohnt.
- **Nie doppelt:** Reservierung in `SocialPosts` wie Story 010, Gegenstand `station:{id}`.
- **Bild** (1080 × 1350, Farben und Schriften wie Story 009):
  - Oben das Titelbild der Station (nur mit `ChannelsAllowed`, sonst Fläche ohne Foto), darauf die Plakette «Neue Füllstation» oder «Füllstation neu beschrieben», Label «Echolot · {Datum}», Name, Ort und Betreiber.
  - Darunter die Gase als Zeile und Chips mit dem, was erfasst ist: Aussenfüllanlage, nur für Mitglieder, Öffnungszeiten, Preise, Zugang, Voraussetzungen, Anleitung, Anfahrt. Es genügt, wenn die Angabe in einer Sprache erfasst ist.
  - Stammt die Station aus dem SUSV: oben rechts das Logo des SUSV, ausser ein Admin hat den Vermerk entfernt.
  - Unten «tauchplaetze.ch» und «Zur Füllstation · Link im Profil».
- **Bildtext:** Name, Ort, Gase, «Link im Profil» und wenige Hashtags. Texte aus `ForecastStrings` (Keys `Social_*`) in vier Sprachen.

## Daten

`FillingStation` ersetzt das geplante `DiveShop` (Entscheid Marc, 22.12.2026). Tauchshops ohne Füllanlage erscheinen nicht: Die Frage der Besucher ist «Wo fülle ich?».

- `FillingStation`: `Id`, `Slug`, `Name`, `Operator` (`Shop`, `Club`, `Other`), `HasOutdoorFilling` (bool), `Access` (`Public`, `MembersOnly`, `Unknown`), `MembershipUrl` (optional), `Location` (geography), Adresse, Gemeinde, Kanton, `WebsiteUrl`, `PriceListUrl`, `ContactUrl`, `Email`, `Phone`, `SusvId`, `SusvDetailUrl` und `OsmId` (optional, eine Station kann beide haben), `SusvAttributionRemoved` (nur Admin), `FirstPublishedAt`, `FirstDescribedAt`, `Status` (Entwurf, öffentlich, archiviert), `CheckedAt`, `CrawlEnabled`.
- **Kanton:** Der SUSV liefert nur PLZ und Ort. Der Import holt den Kanton zur Koordinate bei swisstopo (Kantonsgrenzen, Schnittstelle «identify» von geo.admin.ch), ein Call pro neue Station (Entscheid Marc, 22.12.2026). Bleibt der Kanton leer, fragt der Job am nächsten Tag wieder. Den Kanton braucht der Filter nach Region.
- Stand des Abrufs: Hash des Texts, Zeit des letzten Abrufs, Fehler in Folge. Nicht Teil der Version.
- Gase: pro Gas (`Air`, `Nitrox`, `Trimix`, `Oxygen`, `Argon`) verfügbar ja oder nein und Preis als Text in vier Sprachen.
- Texte in vier Sprachen: Öffnungszeiten der Füllanlage, Öffnungszeiten des Shops (nur bei einem Shop), Zugang und Bezahlung, Voraussetzungen, Anleitung, Anfahrt und Parkplatz.
- Bilder über die bestehenden Medien.
- Versionen wie bei `DiveSite` (Snapshot als JSON).

Die Texte übersetzt die bestehende Übersetzung im CMS.

## Etappen

Die Story ist gross. Sie geht in Etappen, je ein Pull Request (Entscheid Marc, 22.12.2026).

| Etappe | Inhalt |
|---|---|
| **1** | Datenmodell, Erstbestand aus dem SUSV mit Kanton von swisstopo, wöchentlicher Abgleich mit dem SUSV, Seite «Füllstationen» mit Karte, Liste und Filtern, Seite pro Station, Kachel auf der Platzseite, Navigation, Sitemap, Eintrag im Echolot (`fuellstationen`, am 24.12.2026 mit dem Eintrag zum Ergänzen zusammengelegt). |
| **2** | Redaktion, in dieser Reihenfolge: Versionen und Abgleich mit dem SUSV darüber; Moderation mit Listen und Vermerk des SUSV entfernen (Admin); bearbeiten und vorschlagen auf der Website, Übersetzung der Texte; Fotos; Öffnungszeiten in fester Form. |
| **3** | OSM als zweite Quelle, Prüfung beim Import, Zusammenführen der Doppelten, Liste «veraltet». |
| **4** | Monatlicher Abruf der Websites mit Claude, Vorschläge zur Freigabe. |
| **5** | ✅ Neuigkeiten im Echolot und Instagram für neue und erstmals beschriebene Stationen (25.12.2026, vorgezogen). |

Der Erstbestand kommt in Etappe 1 als Seed: Einträge aus SUSV und OSM, bereinigt von Marc am 22.12.2026 (84 Einträge, davon 69 öffentlich und 15 verworfen und archiviert). Doppelte sind zusammengeführt, die Station trägt dann `SusvId` und `OsmId`. So ist beim Go-live alles auf Stand. In Etappe 1 erscheinen die Einträge des SUSV ohne die Prüfung beim Import. Der SUSV pflegt seine Liste selbst. Die Prüfung aus Etappe 3 läuft danach auch über die bestehenden Stationen. Neue Einträge des SUSV nach dem Erstbestand warten als Entwurf, bis die Moderation sie bestätigt. Fehlt ein Eintrag zwei Abgleiche lang beim SUSV, bleibt die Station öffentlich, das Log nennt sie als Warnung, und die Moderation sieht sie als «beim SUSV entfernt». Der erste Lauf braucht mindestens 30 Einträge, sonst legt er keinen Erstbestand an. Ohne Moderation übernimmt der Abgleich in Etappe 1 Änderungen des SUSV an Name, Ort, Website, Zugang, Koordinate, PLZ, Betreiber, Nitrox und Aussenfüllanlage direkt, solange die Redaktion das Feld nicht geändert hat. Ein gescheiterter Abgleich am Montag läuft am nächsten Tag erneut. Luft ist der Standard: Eine Station ohne Angaben zu Gasen oder mit Nitrox erscheint beim Filter «Luft» (Entscheid Marc, 22.12.2026). Die Seite einer Station zeigt keine nächsten Tauchplätze, die Karte steht rechts neben dem Kopf (Entscheid Marc, 22.12.2026). Der Filter zeigt nur Gase, die mindestens eine öffentliche Station füllt. «Füllen heute möglich» braucht Öffnungszeiten in fester Form. Es folgt mit der Redaktion, Etappe 1 zeigt die Zeiten nur als Text.

## Akzeptanzkriterien

1. Die Seite «Füllstationen» ist in vier Sprachen online, in der Navigation und in der Sitemap.
2. Karte und Liste zeigen alle öffentlichen Stationen. Die Filter nach Region und Gas und «In meiner Nähe» funktionieren ohne Fehler auch mit ungültigen Parametern.
3. Die Seite einer Station zeigt Betreiber, Aussenfüllanlage, Zugang, Gase mit Preis, Öffnungszeiten der Füllanlage (bei einem Shop getrennt von denen des Shops), Zugang, Anfahrt mit Links zu Google Maps und Apple Karten und das Datum der Prüfung.
4. Ein Stand älter als 12 Monate zeigt den Hinweis.
5. Die Platzseite zeigt die nächsten Stationen im Umkreis von 10 km, sonst den Hinweis mit Link auf die Seite «Füllstationen».
6. Jedes Konto kann eine neue Station vorschlagen und eine bestehende bearbeiten. Beides läuft über Versionen und Freigabe.
7. Füllanlagen jedes Betreibers (Shop, Club, anderer), mit oder ohne Aussenfüllanlage, lassen sich erfassen und erscheinen in derselben Karte, Liste und Filter.
8. Alle Einträge des SUSV und alle Shops aus OSM sind importiert. Gase aus OSM sind übernommen, wo die Tags sie nennen. Doppelte sind zusammengeführt.
9. Ein Eintrag mit nicht erreichbarer Website (drei Versuche an verschiedenen Tagen) oder geschlossenem Shop wird nicht importiert und steht mit Grund in der Liste «veraltet».
10. Der Job findet eine geänderte Preisliste und legt einen Vorschlag zur Freigabe an. Eine unveränderte Seite erzeugt keinen Vorschlag.
11. Jede Station aus dem SUSV trägt Signet, Vermerk und den Link auf ihren Eintrag bei susv.ch, auf der Seite der Station, in der Liste und auf der Platzseite. Unverändert heisst der Vermerk «Angaben des SUSV», nach einer Änderung von Name, Ort, Website oder Zugang «Grundlage: SUSV». Entfernen kann ihn nur ein Admin.
12. Stationen für Mitglieder zeigen den Hinweis mit Link zur Mitgliedschaft, Stationen mit Zugang «unbekannt» nennen ihn unter «Noch nicht erfasst» mit Link «Ergänzen».
13. Eine neue oder erstmals beschriebene Station erscheint im Echolot und im Abendslot auf Instagram, höchstens einmal. Eine Station des Erstbestands ohne neue Angaben erscheint nicht.
14. Das Echolot hat einen Eintrag in den Neuigkeiten (`id` `fuellstationen`, mit Screenshot der Karte).

## Offene Punkte

| Punkt | Nächster Schritt |
|---|---|
| **Erstbestand:** rund 75 Stationen aus SUSV (52) und OSM (etwa 23 zusätzlich). Viele mit Zugang «unbekannt» und ohne Gase. | Die Redaktion ergänzt nach und nach, zuerst die Shops mit Angaben zum Füllen. |
| **Rückfluss an den SUSV:** Möchte der SUSV unsere Angaben (Gase, Preise, Zeiten, Zugang) zurück? | Marc fragt beim nächsten Kontakt. |
| **Argon:** Argon gibt es meist als Tausch der Flasche, nicht als Füllung. | In der Durchsicht prüfen, ob das Gas bleibt. |
| **Haftung:** Preise und Zeiten können falsch sein. | Hinweis auf jeder Seite: «Angaben ohne Gewähr, Stand {Datum}». |

## Kosten

Keine neue Azure-Ressource. Die Karte nutzt die bestehenden Kacheln.

- Abgleich mit SUSV und OSM: zwei Calls pro Woche.
- Abruf der Websites: rund 60 Stationen pro Monat, je eine bis zwei Anfragen.
- Prüfung beim Import: einmalig rund 75 Websites mit je bis zu zwei Seiten für Claude, etwa 1,5 Mio. Tokens. Das sind einmalig rund CHF 2 bis 5, je nach Modell.
- Claude nur bei geänderten Seiten: geschätzt 10 Seiten pro Monat zu je etwa 10'000 Tokens. Das sind deutlich unter CHF 1 pro Monat. Ein eigenes Budget pro Monat begrenzt die Calls, wie bei der Übersetzung (`cms.md`, `Translation:MonthlyBudgetUsd`). Das Spend-Limit im Workspace der Claude Console gilt zusätzlich.

Kostenwirkung: unter CHF 1 pro Monat.

## Abhängigkeiten

Keine andere Story. Nutzt Versionen und Freigabe (`cms.md`), Medien, Meldungen und die Karte des Verzeichnisses.
