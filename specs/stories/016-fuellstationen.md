# Story 016: Füllstationen

**Status:** 📝 geplant. Aus dem Backlog übernommen am 20.12.2026. Offene Entscheide: siehe «Offene Punkte».

## Ziel

Taucherinnen und Taucher finden die Füllstationen der Schweiz auf einer eigenen Seite. Eine Füllstation ist jede Anlage, an der man Flaschen füllen lassen oder selbst füllen kann: im Tauchshop, als Aussenfüllanlage eines Shops oder als Füllanlage ohne Shop, zum Beispiel an einem Wassersportzentrum in Zürich oder im Verzascatal. Pro Station sehen sie, welche Gase es gibt, was das Füllen kostet, wann die Station offen ist und wie man hinkommt. Die Platzseite zeigt die nächste Füllstation (`features.md`, Phase 1).

Füllstationen erscheinen kostenlos und ohne Hervorhebung (`vision.md`, «Finanzierung»).

## Umfang

### Seite «Füllstationen»

- Eigener Punkt in der Navigation. Adressen: `/de/fuellstationen`, `/en/filling-stations`, `/fr/stations-de-gonflage`, `/it/stazioni-di-ricarica`. Eintrag in der Sitemap (`seo.md`).
- Nicht nach Seen gegliedert. Eine Karte der Schweiz mit allen Stationen und daneben die Liste, wie im Verzeichnis (Desktop nebeneinander, schmal per Umschalter «Liste | Karte»).
- **Filter**, als GET-Formular wie im Verzeichnis (Static SSR, Output Cache):
  - Region: die Grossregionen des BFS, wie in der Gewässer-Übersicht.
  - Gas: Luft, Nitrox, Trimix, Sauerstoff, Argon. Mehrere gelten zusammen.
  - Zugang: «für alle», «für Mitglieder», «unbekannt». Ohne Auswahl erscheinen alle.
  - «In meiner Nähe»: wie im Verzeichnis, die Liste sortiert dann nach Distanz.
- **Sortierung:** alphabetisch, mit Standort nach Distanz. Keine Reihenfolge nach Bezahlung oder Partnerschaft.
- **Liste:** Name, Ort, Art (Shop, Shop mit Aussenfüllanlage, Füllanlage ohne Shop), Zugang, Gase als Chips, «Füllen heute möglich», falls die Öffnungszeiten der Füllanlage das sagen.

### Seite pro Füllstation

Adresse `/de/fuellstationen/{slug}` (übrige Sprachen entsprechend).

- **Gase und Preise:** pro Gas verfügbar ja oder nein, Preis als Text (zum Beispiel «CHF 8.– pro Flasche bis 12 l» oder «CHF –.25 pro Liter O₂»), dazu ein Link auf die Preisliste der Station. Die Preise hängen vom Gas und oft von der Flaschengrösse ab. Ein festes Preismodell passt nicht für alle Stationen.
- **Voraussetzungen:** zum Beispiel «Nitrox nur mit Brevet» oder «Flaschen mit gültiger Prüfung». Text der Station, wir legen keine Regel fest.
- **Art:** Shop, Shop mit Aussenfüllanlage oder Füllanlage ohne Shop.
- **Öffnungszeiten der Füllanlage:** Text, dazu optional «rund um die Uhr» oder «nach Absprache». Für die Liste und die Platzseite zählen diese Zeiten.
- **Öffnungszeiten des Shops:** nur bei einem Shop, eigener Text. Eine Aussenfüllanlage hat oft andere Zeiten als der Shop.
- **Zugang:** «für alle», «für Mitglieder» oder «unbekannt».
  - **Für Mitglieder:** Hinweis «Füllen nur für Mitglieder», dazu der Link auf die Website des Clubs, um Mitglied zu werden. So sehen Besucher, wo sich eine Mitgliedschaft fürs Füllen lohnt.
  - **Unbekannt:** Hinweis «Zugang unbekannt, bitte bei der Station fragen», dazu der Link «Ergänzen» in den Bearbeiten-Modus.
- **Zugang zur Anlage:** zum Beispiel Karte, Code, Abo, Einführung nötig, und wie man bezahlt. Text der Station.
- **Anleitung:** für Stationen mit Selbstbedienung, mit Bildern.
- **Anfahrt und Parkplatz:** Text und Bilder, Koordinate, Links zu Google Maps und Apple Karten, wie in der Kachel «Anfahrt» der Platzseite (`ux.md`, «Tauchplatzseite»).
- **Bilder:** Galerie wie bei den Plätzen (Station, Preisliste, Anfahrt).
- **Kontakt:** Website und Telefon der Station oder des Betreibers. Keine Personennamen.
- **Nächste Plätze:** die drei nächsten Tauchplätze mit Distanz.
- **Stand:** Jeder Block mit Preisen und Öffnungszeiten zeigt das Datum der letzten Prüfung. Ist es älter als 12 Monate, steht dort «Stand älter als ein Jahr, bitte bei der Station prüfen».

### Platzseite

Kachel «Nächste Füllstation» unter «Praktisch» (`ux.md`): Name, Distanz in Luftlinie, die Gase als Chips, Link auf die Seite der Station. Liegen mehrere Stationen im Umkreis von 10 km, zeigt die Kachel die zwei nächsten. Fehlt eine Station im Umkreis von 10 km, steht dort «Keine Füllstation im Umkreis von 10 km» mit Link auf die Seite «Füllstationen», sortiert nach Distanz zum Platz.

### Redaktion

- Füllstationen haben Versionen und Freigabe wie die Plätze (`cms.md`).
- **Neue Füllstation vorschlagen:** wie «Neuer Platz» (`ux.md`). Pflicht sind Name, Art und Koordinate per Klick in die Karte. Alle anderen Felder sind optional. Link auf der Seite «Füllstationen» und in der Kachel der Platzseite.
- **Bestehende Füllstation bearbeiten:** wie der Bearbeiten-Modus der Plätze (`ux.md`). Jedes Konto kann jedes Feld ändern. Die Moderation gibt frei, die Station zeigt bis dahin den freigegebenen Stand.
- Ein Shop schlägt die Änderungen an seiner Station mit einem normalen Konto vor. Es gibt keine eigene Rolle für Shops.
- Besucher melden «Angabe stimmt nicht mehr» über die bestehenden Meldungen (Slice `Reports`).
- Aufgenommen werden auch Füllanlagen nur für Mitglieder (Entscheid Marc, 20.12.2026). Anders als ein Club-Hausplatz sagt eine Füllanlage für Mitglieder etwas Nützliches: Hier kann man füllen, wenn man Mitglied wird.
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

- **Erstbestand aus dem SUSV:** Ein Job übernimmt alle Einträge. Zugang aus dem Tag: «Öffentliche Füllanlage» wird «für alle», «Füllanlage für Mitglieder» wird «für Mitglieder», ohne Tag «unbekannt».
- **Kennzeichnung:** Jede Station aus dem SUSV trägt den Vermerk des SUSV wie die übrigen Daten des SUSV (Stories 003 und 004): das Signet mit «Angaben des SUSV» und den Link «Mehr beim SUSV» auf die Seite des Eintrags bei susv.ch (`DetailUrl`), in der Sprache der Seite, sonst auf Deutsch, in einem neuen Tab. Der Vermerk steht auf der Seite der Station, in der Liste als Signet neben dem Namen und in der Kachel der Platzseite.
- **Wortlaut nach Herkunft** (Entscheid Marc, 20.12.2026): Der Vermerk zeigt, was noch vom SUSV stammt.
  - Name, Ort, Website und Zugang wie vom SUSV geliefert: «Angaben des SUSV».
  - Die Redaktion hat eines dieser Felder geändert: «Grundlage: SUSV», weiter mit Link auf den Eintrag.
  - Der Core vergleicht dafür die Felder mit dem letzten Stand des SUSV. Kein Ermessen nötig.
- **Vermerk entfernen:** nur `Admin`, nicht `Moderator`. Häkchen «Vermerk des SUSV entfernen» an der Station, für Fälle, in denen die Station nichts mehr mit dem Eintrag des SUSV gemein hat. Lässt sich zurücknehmen. Die Änderung steht mit Konto und Zeit in den Versionen. Der Core prüft die Rolle selbst.
- **Ergänzte Angaben:** Gase, Preise, Öffnungszeiten und Anleitung kommen nicht vom SUSV. Sie stehen ohne Vermerk des SUSV, mit dem eigenen Datum der Prüfung.
- **Zusage:** Der SUSV erlaubt die Nutzung seiner Daten. Das gilt auch für die Füllstationen, und wir nutzen sie (Entscheid Marc, 20.12.2026).
- **Abgleich:** Neue Einträge des SUSV erscheinen in der Moderation zur Bestätigung, wie bei den Einschränkungen. Ändert der SUSV Name, Ort, Website oder Tag, schlägt der Job die Änderung vor. Ein Wert, den die Redaktion geändert hat, bleibt.

### OpenStreetMap als Ergänzung

Abfrage über die Overpass API am 20.12.2026: 30 Objekte mit `shop=scuba_diving` in der Schweiz, davon 21 mit Website und 14 mit Öffnungszeiten. Angaben zum Füllen fehlen fast überall (2 bis 3 Shops mit Tags wie `scuba_diving:air_filling`). OSM ergänzt den SUSV um Shops, die dort fehlen. Quellenangabe «© OpenStreetMap-Mitwirkende, ODbL» (`data-sources.md`, «OpenStreetMap»).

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

## Daten

Die Spec plant bisher `DiveShop` mit `HasFillingStation` (`datastructure.md`, «DiveShop»). Die Story ersetzt das durch `FillingStation` (Begriff aus `ubiquitous-language.md`):

- `FillingStation`: `Id`, `Slug`, `Name`, `Kind` (`Shop`, `ShopWithOutdoorFilling`, `StandaloneFilling`), `Access` (`Public`, `MembersOnly`, `Unknown`), `MembershipUrl` (optional), `Location` (geography), Adresse, Gemeinde, Kanton, `WebsiteUrl`, `PriceListUrl`, `Phone`, `SusvId`, `SusvDetailUrl` und `OsmId` (optional), `SusvAttributionRemoved` (nur Admin), `Status` (öffentlich, verborgen), `CheckedAt`, `CrawlEnabled`.
- Stand des Abrufs: Hash des Texts, Zeit des letzten Abrufs, Fehler in Folge. Nicht Teil der Version.
- Gase: pro Gas (`Air`, `Nitrox`, `Trimix`, `Oxygen`, `Argon`) verfügbar ja oder nein und Preis als Text in vier Sprachen.
- Texte in vier Sprachen: Öffnungszeiten der Füllanlage, Öffnungszeiten des Shops (nur bei einem Shop), Zugang und Bezahlung, Voraussetzungen, Anleitung, Anfahrt und Parkplatz.
- Bilder über die bestehenden Medien.
- Versionen wie bei `DiveSite` (Snapshot als JSON).

Die Texte übersetzt die bestehende Übersetzung im CMS.

## Akzeptanzkriterien

1. Die Seite «Füllstationen» ist in vier Sprachen online, in der Navigation und in der Sitemap.
2. Karte und Liste zeigen alle öffentlichen Stationen. Die Filter nach Region und Gas und «In meiner Nähe» funktionieren ohne Fehler auch mit ungültigen Parametern.
3. Die Seite einer Station zeigt Art, Zugang, Gase mit Preis, Öffnungszeiten der Füllanlage (bei einem Shop getrennt von denen des Shops), Zugang, Anfahrt mit Links zu Google Maps und Apple Karten und das Datum der Prüfung.
4. Ein Stand älter als 12 Monate zeigt den Hinweis.
5. Die Platzseite zeigt die nächsten Stationen im Umkreis von 10 km, sonst den Hinweis mit Link auf die Seite «Füllstationen».
6. Jedes Konto kann eine neue Station vorschlagen und eine bestehende bearbeiten. Beides läuft über Versionen und Freigabe.
7. Eine Füllanlage ohne Shop lässt sich erfassen und erscheint in Karte, Liste und Filter wie jede andere Station.
8. Alle Einträge des SUSV sind importiert, mit Zugang aus dem Tag oder «unbekannt». Die Shops aus OSM, die beim SUSV fehlen, sind durchgesehen.
9. Der Job findet eine geänderte Preisliste und legt einen Vorschlag zur Freigabe an. Eine unveränderte Seite erzeugt keinen Vorschlag.
10. Jede Station aus dem SUSV trägt Signet, Vermerk und den Link auf ihren Eintrag bei susv.ch, auf der Seite der Station, in der Liste und auf der Platzseite. Unverändert heisst der Vermerk «Angaben des SUSV», nach einer Änderung von Name, Ort, Website oder Zugang «Grundlage: SUSV». Entfernen kann ihn nur ein Admin.
11. Stationen für Mitglieder zeigen den Hinweis mit Link zur Mitgliedschaft, Stationen mit Zugang «unbekannt» den Hinweis mit Link «Ergänzen».
12. Das Echolot hat einen Eintrag in den Neuigkeiten (`id` `filling-stations`, mit Screenshot der Karte).

## Offene Punkte

| Punkt | Nächster Schritt |
|---|---|
| **Navigationspunkt:** eigener Punkt im Kopf oder nur im Fuss und auf der Platzseite? Der Kopf hat wenig Platz, schmal noch weniger. | Entscheid Marc. Vorschlag: im Kopf, schmal im Menü. |
| **`DiveShop` ersetzen:** Tauchshops ohne Füllstation erscheinen dann nicht. | Entscheid Marc. Vorschlag: ja, ersetzen. Die Frage der Besucher ist «Wo fülle ich?». |
| **Erstbestand:** 52 Einträge beim SUSV, 30 Shops in OSM, teils dieselben. 31 Einträge des SUSV mit Zugang «unbekannt». | Die Redaktion ergänzt nach und nach. Shops aus OSM, die beim SUSV fehlen, übernimmt die Redaktion nach Durchsicht. |
| **Rückfluss an den SUSV:** Möchte der SUSV unsere Angaben (Gase, Preise, Zeiten, Zugang) zurück? | Marc fragt beim nächsten Kontakt. |
| **Argon:** Argon gibt es meist als Tausch der Flasche, nicht als Füllung. | In der Durchsicht prüfen, ob das Gas bleibt. |
| **Haftung:** Preise und Zeiten können falsch sein. | Hinweis auf jeder Seite: «Angaben ohne Gewähr, Stand {Datum}». |

## Kosten

Keine neue Azure-Ressource. Die Karte nutzt die bestehenden Kacheln.

- Abgleich mit SUSV und OSM: zwei Calls pro Woche.
- Abruf der Websites: rund 60 Stationen pro Monat, je eine bis zwei Anfragen.
- Claude nur bei geänderten Seiten: geschätzt 10 Seiten pro Monat zu je etwa 10'000 Tokens. Das sind deutlich unter CHF 1 pro Monat. Ein eigenes Budget pro Monat begrenzt die Calls, wie bei der Übersetzung (`cms.md`, `Translation:MonthlyBudgetUsd`). Das Spend-Limit im Workspace der Claude Console gilt zusätzlich.

Kostenwirkung: unter CHF 1 pro Monat.

## Abhängigkeiten

Keine andere Story. Nutzt Versionen und Freigabe (`cms.md`), Medien, Meldungen und die Karte des Verzeichnisses.
