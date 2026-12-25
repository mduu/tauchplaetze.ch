# Datenstruktur

Diese Spec beschreibt die Entitäten in Azure SQL. Entitäten und Felder heissen englisch. Ein `DbContext` im Core: `TauchplaetzeDbContext`.

## Grundregeln

- **Geodaten** mit NetTopologySuite (`UseNetTopologySuite()`), SQL-Typ `geography`, SRID 4326 (WGS84). Die Umkreissuche läuft in der Datenbank (`Location.IsWithinDistance(...)`).
- **IDs:** `Guid` (Version 7, sortierbar) für fachliche Entitäten. `int` für kleine Stammdaten (`WaterBody`).
- **Enums** stehen als Text in der Datenbank (`nvarchar(20)`). So bleibt eine Row lesbar, auch wenn sich die Reihenfolge der Werte ändert. Flags-Enums (`Features`) stehen als `int`.
- **Zeit:** `DateTimeOffset` in UTC für Zeitpunkte. `DateOnly` für Prognosetage (Schweizer Lokalzeit, `Europe/Zurich`).
- **Optimistische Sperre:** `rowversion` auf allen Entitäten, die im CMS bearbeitet werden.
- **Slugs:** eindeutig, aus dem deutschen Namen gebildet, ohne Umlaute (`riff-williams-herrliberg`). Ein geänderter Slug erzeugt einen 301-Redirect (Tabelle `SlugRedirects`).
- **Übersetzbare Texte** stehen in eigenen Tabellen `{Entity}Translations` mit `Culture` (`de`, `en`, `fr`, `it`). Deutsch ist Pflicht, die anderen Sprachen sind optional. Fehlt eine Sprache, zeigt die Seite Deutsch mit einem Hinweis (siehe `i18n.md`).
- **Grosse Rohdaten** (Antworten der Datenquellen) liegen in Blob Storage, nicht in SQL. So bleibt die Datenbank klein (Free Offer: 32 GB).

## Entitäten

### WaterBody

Stammdaten der Gewässer, schweizweit: Seen und Flüsse (Entscheid Marc, 17.10.2026). Tabelle `WaterBodies`. Der Seed steht vorerst in `Features/WaterBodies/Seed/water-bodies.json` (Gewässer mit Plätzen; die Schlüssel für Alplakes seit 19.10.2026 für alle Seen mit Plätzen, die Alplakes abdeckt). Der Command `SeedWaterBodies` legt fehlende Gewässer an. Bei bestehenden füllt er nur leere Angaben: Lage einer Station, `AlplakesLakeKey`, `AlplakesModel3d`, `AlplakesSimstratKey`, `SatellitePoint`, `Elevation`. Ein gesetzter Wert bleibt. Nur `Facts` gilt immer so, wie er im Seed steht. Später kommt der Seed aus dem Gewässernetz von swisstopo (swissTLM3D, `data-sources.md`).

| Feld | Typ | Bemerkung |
|---|---|---|
| `Id` | int | |
| `Slug` | string(80) | eindeutig, z.B. `zuerichsee` |
| `NameDe` | string(100) | amtlicher Name, Pflicht |
| `NameEn`, `NameFr`, `NameIt` | string(100), optional | Übersetzung, siehe `ubiquitous-language.md`. Fehlt sie, gilt der deutsche Name. Kleine Gewässer haben meist keine. |
| `WaterBodyType` | enum | `Lake`, `River` |
| `Outline` | geography (optional) | Umriss für die Karte |
| `Centroid` | geography | Mittelpunkt |
| `SwissTlmId` | string(40), optional | Kennung im Gewässernetz von swisstopo |
| `AlplakesLakeKey` | string(50), optional | Schlüssel des Sees für 3D-Modell und Satellit (z.B. `zurich`) |
| `AlplakesModel3d` | string(50), optional | Modellname für 3D-Simulationen (z.B. `delft3d-flow`, `mitgcm`) |
| `AlplakesSimstratKey` | string(50), optional | Schlüssel im 1D-Modell Simstrat (z.B. `lowerzurich`). Weicht oft vom 3D-Schlüssel ab. |
| `SatellitePoint` | geography (Point), optional | Standardpunkt seewärts für Satellitenwerte |
| `Elevation` | int, optional | Höhe des Seespiegels in m ü. M., gerundet. Einmalig aus swissALTI3D über den Höhendienst von swisstopo am Satellitenpunkt bzw. in der Mitte bestimmt (20.10.2026, Seed). Flüsse ohne Wert. Grundlage für die Notiz «Bergsee» ab 700 m (`forecast.md`, «Rangliste»). |
| `IsActive` | bool | |
| `Facts` | nvarchar(max), optional | Steckbrief als JSON (`WaterBodyFacts`): Wikidata-ID, maximale Tiefe, Fläche, Stausee mit Staumauer und Jahr, Zu- und Abflüsse (Namen in vier Sprachen), Titel der Wikipedia-Artikel. Aus dem Seed, der Seed überschreibt ihn bei jedem Start (Story 014). |
| `Bottom` | int (Flags) | Grund: Steilwände, Hang, flacher Grund, Stein und Fels, Kies, Schlick, Pflanzen. Pflegt die Moderation. |
| `KnownForDe/En/Fr/It` | nvarchar(600), optional | Wofür das Gewässer bei Tauchern bekannt ist. Fehlt eine Sprache, gilt Deutsch. Pflegt die Moderation, ohne Revisionen. |

### WaterBodyHydroStation

Zuordnung der BAFU-Stationen zu einem Gewässer. PK: (`WaterBodyId`, `StationId`).

| Feld | Typ | Bemerkung |
|---|---|---|
| `StationId` | string(20) | BAFU-Stationsnummer |
| `Name` | string(100) | |
| `Role` | enum | `Inflow` (Zufluss eines Sees), `River` (Station am Fluss selbst, für Flussplätze), `Level` (Pegel eines Sees, `forecast.md`, «Seepegel») |
| `Weight` | decimal, optional | Anteil am Teilwert «Zuflüsse», nur bei `Inflow` |
| `Location` | geography (Point), optional | Lage der Station. Ein Flussplatz nimmt die nächste Station mit Rolle `River` (`forecast.md`, «Abfluss»), ein Seeplatz die nächste mit Rolle `Level`. Der Seed ergänzt eine fehlende Lage. |
| `Mouth` | geography (Point), optional | Mündung eines Zuflusses (Rolle `Inflow`) in den See. Daraus folgt sein Gewicht am Platz (`forecast.md`, `rules-1.5`). Es gilt immer die Mündung aus dem Seed, sie ist im Admin nicht bearbeitbar. Stationen unter `removedHydroStations` entfernt der Seed. |

### WaterBodyWeatherStation (geplant)

Noch nicht im Code (Stand 21.10.2026). Zuordnung der SwissMetNet-Stationen zu einem Gewässer. PK: (`WaterBodyId`, `StationId`). Felder: `StationId` (string(10), z.B. `WAE`), `Name`, `SortOrder` (erste Station mit Daten gilt).

### DiveSite

Der Tauchplatz. Nur `Name`, `Location` und `WaterBodyId` sind Pflicht (Ausbaustufe 0). Ausbaustufe (Dokumentation) und Datenstufe (Prognose) sind unabhängig voneinander (`cms.md`, `forecast.md`). Bedeutung der Bewertungen und Abschnitte: siehe `dive-site.md`.

| Feld | Typ | Bemerkung |
|---|---|---|
| `Id` | Guid | |
| `Slug` | string(120) | eindeutig |
| `Name` | string(120) | Eigenname, wird nicht übersetzt |
| `OtherNames` | nvarchar(1000), optional | weitere Namen als JSON-Array mit Umlauten im Klartext (`dive-site.md`, «Auch bekannt als»). `null` ohne. Ungültiges JSON gilt beim Lesen als keine Namen (Warnung im Log). Teil der Revision. |
| `WaterBodyId` | int | FK `WaterBody` |
| `Location` | geography (Point) | Position des Platzes (für Prognose und Karte) |
| `Municipality` | string(80), optional | Gemeinde |
| `Canton` | string(2), optional | Kürzel, z.B. `ZH` |
| `MaxDepth` | int, optional | Meter |
| `DifficultyRating` | tinyint, optional | 1–5, Stufe |
| `WallRating` | tinyint, optional | 1–5, Steilwand |
| `MarineLifeRating` | tinyint, optional | 1–5, UW-Leben |
| `WrecksRating` | tinyint, optional | 1–5, Wracks und Gegenstände |
| `CurrentRating` | tinyint, optional | 1–5, Stufe |
| `SurroundingsRating` | tinyint, optional | 1–5, Umgebung ausserhalb des Wassers |
| `Access` | enum, optional | `Shore`, `Boat`, `ShoreAndBoat` |
| `Features` | flags enum | `Plateau`, `Cave`, `River`, `IceDiving`, `Training` (Wand und Wrack kommen aus den Bewertungen) |
| `HasDivingBan` | bool | Tauchverbot (dauernd oder zeitweise) |
| `InflowStationOverride` | string(20), optional | BAFU-Stationsnummer mit 4 Ziffern (die Validierung lehnt anderes ab), falls der Platz nahe einer Mündung liegt (überschreibt die Stationen des Sees). An einem Fluss die Station der Kachel «Abfluss» statt der nächsten. |
| `DischargeLowFrom`, `DischargeMediumFrom`, `DischargeStrongFrom` | decimal(7,1), optional | Schwellen des Abflusses in m³/s für die Kachel «Abfluss»: ab hier gering, mittel, stark. Nur alle drei zusammen und steigend. Nur Moderation. Ohne sie gilt der Median der letzten 30 Tage. |
| `SatellitePoint` | geography (Point), optional | eigener Punkt seewärts für Satellitenwerte. Ohne ihn gilt `WaterBody.SatellitePoint`. |
| `ForecastDisabled` | bool | Prognose für den Platz ausgeschaltet (Datenstufe 0) |
| `DataLevel` | tinyint (0–3), optional | vom Job berechnet, Stand des letzten Laufs, siehe `forecast.md`. `null` bis zum ersten Lauf (noch nicht berechnet). Nicht Teil der Revision. |
| `Status` | enum | `Draft`, `Published`, `Archived` |
| `ContentLevel` | int (0–2) | berechnet und gespeichert, siehe `cms.md` |
| `HeroMediaId` | Guid, optional | Titelbild, ein `MediaItem` des Platzes (ohne FK, Teil der Version) |
| `Sketch` | nvarchar(max), optional | Tauchskizze als JSON: Liste von Elementen mit `id`, `kind` (Name aus `SketchKind`; die Revision speichert die Zahl, darum Werte nie ändern, neue Arten hinten anhängen; eine unbekannte Art fällt beim Lesen weg), `points` (`latitude`, `longitude`), `depth` (m, optional), `texts` (`culture`, `label`). Teil der Revision. `null` ohne Skizze. |
| `CreatedAt`, `UpdatedAt` | DateTimeOffset | |
| `FirstDescribedAt` | DateTimeOffset, optional | Freigabe der ersten Version mit Text (`cms.md`, «Erste Beschreibung»). Bleibt danach unverändert. Für die Neuigkeiten im Echolot. |
| `CreatedBy`, `UpdatedBy` | string | Benutzer-ID |
| `RowVersion` | rowversion | |

Alle `…Rating`-Felder haben einen Check Constraint `BETWEEN 1 AND 5`. Im Code sind sie ein Value Object `Rating` (`byte`, validiert 1–5).

### DiveSiteTranslation

| Feld | Typ | Bemerkung |
|---|---|---|
| `DiveSiteId` | Guid | PK-Teil |
| `Culture` | string(2) | PK-Teil |
| `UnderwaterDescription` | nvarchar(max), optional | Unter Wasser. Einfaches Markdown wie alle Texte der Übersetzung (siehe `design-system.md`, `SiteTextBlock`) |
| `SurroundingsInfo` | string(2000), optional | Umgebung ausserhalb des Wassers |
| `ApproachInfo` | string(2000), optional | Anfahrt und Parkplatz, Gebühren |
| `HazardsInfo` | string(2000), optional | Gefahren, Schiffsverkehr, Verbote |
| `FacilitiesInfo` | string(1000), optional | Restaurants und Toiletten |
| `DivingBanNote` | string(500), optional | Erklärung zum Tauchverbot |
| `IsMachineTranslated` | bool | `true`, wenn automatisch übersetzt und noch nicht geprüft |

### DiveSiteEntryPoint

Einstieg, Ausstieg oder Ort an Land (Parkplatz, Toilette, Flaggenhalter) eines Platzes. Ein Platz hat null bis viele.

| Feld | Typ | Bemerkung |
|---|---|---|
| `Id` | Guid | |
| `DiveSiteId` | Guid | FK `DiveSite`, Cascade Delete |
| `Location` | geography (Point) | Pin auf der Karte |
| `Kind` | enum | `EntryAndExit` (Standard), `Entry`, `Exit`, `Parking`, `Toilet`, `FlagHolder` |
| `SortOrder` | int | erster Eintrag = Hauptzugang |

Übersetzbar in `DiveSiteEntryPointTranslation` (`EntryPointId`, `Culture`, `Name` string(80) optional, `Description` string(1000) optional).

Der Einstieg gehört zum Aggregat `DiveSite`. Er wird nur über den Platz gespeichert und ist Teil der Revision.

### DiveSiteNotice

Wichtiger Hinweis zu einem Platz (`dive-site.md`, «Hinweise»). Ein Platz hat null bis viele Hinweise.

| Feld | Typ | Bemerkung |
|---|---|---|
| `Id` | Guid | |
| `DiveSiteId` | Guid | FK `DiveSite`, Cascade Delete |
| `Kind` | enum | `Info`, `Warning`, `Closure` |
| `ValidFrom` | date, optional | erster gültiger Tag, Schweizer Zeit |
| `ValidUntil` | date, optional | letzter gültiger Tag (inklusive) |
| `RecursYearly` | bool | nur mit beiden Daten. Es zählen Tag und Monat (Story 003, geplant) |
| `SortOrder` | int | Reihenfolge der Redaktion |

Übersetzbar in `DiveSiteNoticeTranslation` (`NoticeId`, `Culture`, `Text` string(500)). Deutsch ist Pflicht.

Der Hinweis gehört zum Aggregat `DiveSite` und ist Teil der Revision (Feld `notices` im Snapshot, fehlt bei Versionen ohne Hinweise).

### SusvEntry

Eintrag des SUSV zu einem Tauchplatz, importiert vom Job `ImportSusvEntries` (ADR-013, `stories/002-susv-import-und-moderation.md`). Nicht Teil der Revision und nicht im Inhaltspaket.

| Feld | Typ | Bemerkung |
|---|---|---|
| `Id` | Guid | |
| `SourceId` | int | `id` der Quelle. Eindeutig zusammen mit `Topic` |
| `Topic` | enum | `Restriction`, `Defibrillator`, `MobileToilet`, `SupportProject`, `InclusiveSite` |
| `Location` | geography (Point) | Koordinate der Quelle, nur für den Vorschlag der Plätze |
| `SourcePublishedAt` | DateTimeOffset, optional | `date` der Quelle |
| `ContentHash` | char(64) | SHA-256 über Titel, Kurztext, Text und Datum aller Sprachen der Quelle. Ändert er sich, gilt der Eintrag als geändert |
| `FirstSeenAt`, `LastSeenAt` | DateTimeOffset | erster und letzter Lauf mit diesem Eintrag |
| `MissedRuns` | tinyint | Läufe in Folge ohne den Eintrag. Ab 2 setzt der Job `RemovedAt` |
| `RemovedAt` | DateTimeOffset, optional | bei der Quelle entfernt. Der Eintrag ist unsichtbar. Erscheint er wieder, wird das Feld leer |
| `ReviewStatus` | enum | `Pending` (Standard), `Confirmed`, `Ignored` |
| `ChangedSinceReview` | bool | Die Quelle hat den Eintrag nach der Prüfung geändert |
| `NoticeKind` | enum, optional | `Info`, `Warning`, `Closure`. Pflicht bei `Restriction` mit `Confirmed`, sonst leer |
| `ValidFrom`, `ValidUntil` | date, optional | nur `Restriction`, wie bei `DiveSiteNotice` |
| `RecursYearly` | bool | nur mit beiden Daten. Es zählen Tag und Monat |
| `ReviewedAt`, `ReviewedBy` | optional | letzte Prüfung durch die Moderation |
| `FirstConfirmedAt` | DateTimeOffset, optional | erste Bestätigung, bleibt danach unverändert. Ab ihr erscheint der Eintrag einmal auf Instagram (Story 013). Die Migration setzte bei bestätigten Einträgen `ReviewedAt` |
| `TextsFetchedOn` | date, optional | Tag des letzten vollen Abrufs der Detailseiten (montags, nur Einschränkungen) |

Übersetzbar in `SusvEntryTranslation` (`EntryId`, `Culture`, `Title` string(200), `Teaser` string(300) optional, `Text` string(4000) optional, `DetailUrl` string(500), `IsMachineTranslated`, `ReviewedTitle` und `ReviewedText` (4000) optional: Stand der letzten Prüfung, für den Vergleich «geändert seit der Prüfung»). Deutsch ist Pflicht. `fr` und `it` kommen aus der Quelle, `en` aus der automatischen Übersetzung, mit dem deutschen `DetailUrl`.

Zuordnung zu Plätzen in `SusvEntrySite` (`EntryId`, `DiveSiteId`), PK über beide, je Cascade Delete. Nur bei `Confirmed`.

Sichtbar ist ein Eintrag mit `Confirmed`, ohne `RemovedAt`, an einem veröffentlichten Platz. Eine `Restriction` muss dazu am Tag gültig sein.

### ShippingFeature

Objekt der Schifffahrt für die Ebene «Schifffahrt» (`stories/005-tauchen-und-schifffahrt.md`). Das Skript `tools/shipping/` schreibt den Seed `Features/Shipping/Seed/shipping-features.json` (`data-sources.md`, «Schifffahrt»). Beim Start gleicht `SeedShippingFeatures` die Tabelle mit dem Seed ab: neue anlegen, geänderte nachführen, fehlende entfernen. Nicht Teil der Revision.

| Feld | Typ | Bemerkung |
|---|---|---|
| `Id` | int | |
| `Kind` | enum | `LandingStage` (Punkt), `FerryRoute` (Linie), `Harbour` (Fläche) |
| `Name` | string(120), optional | Name der Schiffstation oder des Hafens, nicht übersetzt |
| `Geometry` | geography | WGS84. Der äussere Ring einer Fläche läuft gegen den Uhrzeigersinn (SQL Server). Ohne Spatial Index: rund 500 Objekte |
| `Source` | enum | `Bav`, `OpenStreetMap` |
| `SourceKey` | string(40) | Nummer der Haltestelle bzw. OSM-Id. Eindeutig mit `Source` |

### SiteTerrain

Höhenraster der 3D-Ansicht eines Platzes und Stand seiner Berechnung (`stories/007-platz-in-3d.md`, `data-sources.md`, «Höhenraster für die 3D-Ansicht»). Der Job `GenerateTerrains` schreibt die Zeile. Fehlt sie, rechnet der Job. Nicht Teil der Revision, nicht im Inhaltspaket (der lokale Job rechnet selbst).

| Feld | Typ | Bemerkung |
|---|---|---|
| `DiveSiteId` | Guid | Schlüssel, FK auf `DiveSite`, Cascade |
| `Status` | enum | `Ready`, `NoBathymetry`, `NotEnoughData`, `Requested` («3D neu rechnen»), `Failed` |
| `Latitude`, `Longitude` | double | Koordinate des Platzes bei der Berechnung. Mehr als 20 m Abweichung: neu rechnen |
| `East`, `North` | int | Ecke im Südwesten in LV95, zur Datei |
| `Lake` | string(40), optional | See von swissBATHY3D |
| `File` | string(80), optional | Datei im Container `terrain`. Bleibt nach einem Fehler, damit das bisherige Raster sichtbar bleibt. Zwei Plätze mit gleichem Ausschnitt teilen eine Datei; gelöscht wird sie erst, wenn keine Zeile sie mehr nennt |
| `CheckedAt` | datetimeoffset | Letzter Versuch. Nach `Failed` frühestens einen Tag später ein neuer |
| `Version` | int | `TerrainRules.Version` bei der Berechnung. Ist sie älter, rechnet der Job neu (Migration `TerrainVersion`: bestehende Zeilen 0) |

### JobRun

Ein Lauf eines Jobs mit Arbeit (`cms.md`, «Jobs», seit 30.11.2026). Läufe ohne Arbeit fehlen, die Prognose hat eigene Läufe (`ForecastRun`). Der nächste Lauf desselben Jobs löscht Läufe, die älter als 30 Tage sind.

| Feld | Typ | Bemerkung |
|---|---|---|
| `Id` | long | Schlüssel (Identity) |
| `Job` | enum | `JobName`, z.B. `Discharge`, `Terrain`, `MailQueue`. Index mit `StartedAt` |
| `StartedAt`, `FinishedAt` | datetimeoffset | |
| `Outcome` | enum | `Succeeded`, `Partial`, `Failed`, `Skipped` (Lock) |
| `Counters` | string(500) | Zähler als JSON, z.B. `{"checked":5,"ready":2}`. Die Plattform übersetzt die Namen |
| `Error` | string(1000), optional | Fehlertext, gekürzt |

### SocialPost

Ein Post auf Instagram (Story 009, Story 010, Story 013). Der Job reserviert die Zeile vor dem Senden. Was hier steht, postet er nie ein zweites Mal.

| Feld | Typ | Bemerkung |
|---|---|---|
| `Id` | long | Schlüssel (Identity) |
| `Date` | date | Tag des Posts (Schweiz). Unique mit `Kind`, ausser bei `Susv` (gefiltert) |
| `Kind` | enum (string(20)) | `Story` (täglich), `Weekend` (Freitag), `Echolot` (am Abend: neue Funktion, neu beschriebener Platz oder Füllstation), `Susv` (nach der Bestätigung eines Eintrags des SUSV, auch mehrere pro Tag) |
| `Subject` | string(100), optional | Gegenstand eines Posts: `news:{id}` (Eintrag in `news.json`), `site:{id}` (Platz), `station:{id}` (Füllstation) oder `susv:{id}` (Eintrag des SUSV). Unique (gefiltert): Nichts erscheint zweimal. Leer bei `Story` und `Weekend` |
| `DiveSiteSlugs` | string(400) | Slugs der gezeigten Plätze, mit Komma |
| `MediaId` | Guid, optional | gezeigtes Titelbild. Belegt, welches Foto mit welcher Erlaubnis erschien |
| `ExternalId` | string(100), optional | ID des Posts bei Instagram. Leer: Das Veröffentlichen scheiterte oder läuft gerade, der Post ist vielleicht erschienen. Kein zweiter Versuch, damit nie ein Post doppelt erscheint |
| `PostedAt` | datetimeoffset | Zeitpunkt der Reservierung |

### Analyse (UsageDays, UsagePages, UsageSources, UsageDevices, UsageBots, UsageNotFound, UsageMinutes, UsageHours, UsageHourSources, AppStarts)

Tagessummen der Nutzung (Story 011, ADR-014, seit 09.12.2026). Nur Zähler, keine Rohdaten, keine IP-Adresse, kein User-Agent, kein Hash. `Date` ist der Schweizer Kalendertag. Jeder Flush addiert seinen Zuwachs (`MERGE`, ein Round Trip für alle Tabellen in einer Transaktion). Jeder `MERGE` gruppiert seine Quelle nach dem Schlüssel: Werte, die nur die Collation gleich sieht, ergeben so eine Row. Der Schlüssel ist bei allen zusammengesetzt und beginnt mit `Date`. So reicht er für die Abfrage eines Zeitraums, ein weiterer Index ist nicht nötig.

| Tabelle | Schlüssel | Zähler | Bemerkung |
|---|---|---|---|
| `UsageDays` | `Date` | `Visitors`, `PageViews`, `BotHits`, `BotNotFound` (int) | `Visitors`: eindeutige Besucher des Tages (Tages-Hash). `BotHits`: Anfragen von Bots auf Seiten mit 200. `BotNotFound`: Anfragen von Bots mit 404, ohne Pfad (Entscheid Marc, 09.12.2026), dazu typische Adressen von Scannern (`.php`, `.env`, `wp-` …) mit dem User-Agent eines Browsers |
| `UsagePages` | `Date`, `Kind`, `Key`, `Language` | `Views` | `Kind`: `PageKind` als Text (string(20)), z.B. `DiveSite`, `WaterBody`, `Start`. `Key`: Slug bei Platz, Gewässer und Füllstation (string(120)), sonst leer. `Language`: `de`, `en`, `fr`, `it`. Nur Menschen mit 200, nie 404 |
| `UsageSources` | `Date`, `Source` | `Visitors` | Herkunft des ersten Aufrufs eines Besuchers am Tag (string(100)): `google`, `bing`, `duckduckgo`, `ecosia`, `yahoo`, `search`, `instagram`, `facebook`, `direct`, `other`, sonst die Domain einer Website oder der Wert von `utm_source` |
| `UsageDevices` | `Date`, `Device` | `Visitors` | `Mobile`, `Tablet`, `Desktop` (string(10)) |
| `UsageBots` | `Date`, `Bot` | `Hits` | Name des Bots (string(40)), unbekannte als `other`. Nur Anfragen mit 200 |
| `UsageNotFound` | `Date`, `Path` | `Hits` | Pfad mit 404 von Menschen, ohne Query, klein geschrieben, ohne Leerzeichen am Ende, höchstens 200 Zeichen (nvarchar(200)), höchstens 200 Pfade pro Tag und Prozess |
| `UsageMinutes` | `Minute` (datetime2(0), UTC) | `PageViews`, `Visitors`, `BotHits`, `BotNotFound`, `NotFound`, `Requests`, `Errors` | Story 012. `NotFound`: 404 von Menschen. `Requests`: alle Antworten der App. `Errors`: Status ab 500. Der Flush löscht Minuten nach 48 Stunden |
| `UsageHours` | `Date`, `Hour` (tinyint, Schweizer Zeit) | `Visitors`, `PageViews` | Story 012. Ein Besucher zählt in der Stunde seines ersten Aufrufs am Tag |
| `UsageHourSources` | `Date`, `Hour`, `Source` | `Visitors` | Story 012. Herkunft wie `UsageSources`, pro Stunde |

`AppStarts` (Story 012): `Id` (int, Identity), `StartedAt` (datetimeoffset, Index), `Commit` (string(40), null ohne Commit). Ein Start der App, als letzter Schritt der Vorbereitung der Datenbank. Ein anderer Commit als beim Start davor ist ein Deploy.

### DiveSiteRevision

Eine Version eines Platzes. Jede Speicherung im CMS erzeugt eine. Ablauf und Datenschutz in `cms.md`, Entscheid in ADR-008.

Die Row in SQL enthält nur die Metadaten. Der Inhalt liegt als JSON in Blob Storage (`revisions/{diveSiteId}/{number}.json`, privat). So bleibt die Datenbank klein. Die aktuelle freigegebene Version steht zusätzlich in den Tabellen `DiveSites`, `DiveSiteTranslations`, `DiveSiteEntryPoints`, `DiveSiteNotices` und `MediaItems`. Nur sie lesen die öffentlichen Seiten.

| Feld | Typ | Bemerkung |
|---|---|---|
| `Id` | Guid | |
| `DiveSiteId` | Guid | |
| `Number` | int | fortlaufend pro Platz, eindeutig mit `DiveSiteId` |
| `BaseNumber` | int, optional | freigegebene Version, auf der die Änderung aufbaut. `null` beim ersten Vorschlag eines neuen Platzes |
| `Status` | enum | `Pending`, `Approved`, `Rejected`, `Withdrawn`. Concurrency Token, auch bei `FillingStationRevisions`: Entscheiden zwei Personen gleichzeitig, gilt die erste, die zweite bekommt einen Hinweis |
| `SnapshotPath` | string(300) | Blob-Pfad des Inhalts |
| `SnapshotHash` | string(64) | SHA-256 des Inhalts. Erkennt eine Speicherung ohne Änderung und prüft die Integrität. |
| `SnapshotVersion` | int | Format des JSON. Ein neuer Code liest alle alten Formate. |
| `Comment` | string(500), optional | Änderungsnotiz der Autorin oder des Autors |
| `AuthorId` | string, optional | Konto. `null` nach Löschung des Kontos |
| `CreatedAt` | DateTimeOffset | |
| `ReviewerId` | string, optional | Konto, das freigegeben oder abgelehnt hat |
| `ReviewedAt` | DateTimeOffset, optional | |
| `ReviewComment` | string(500), optional | Begründung bei Ablehnung |
| `RedactedAt`, `RedactedBy` | optional | gesetzt, wenn der Inhalt nachträglich geschwärzt wurde |

- Index `(DiveSiteId, Status)` für die Liste der offenen Vorschläge.
- Reihenfolge beim Speichern: zuerst den Blob schreiben, dann die Row. Ein Blob ohne Row ist harmlos und wird aufgeräumt. Eine Row ohne Blob darf es nicht geben.
- Gleicher `SnapshotHash` wie die Basis: keine neue Version (idempotent).

### SlugRedirect

| Feld | Typ |
|---|---|
| `OldSlug` | string(120), PK |
| `DiveSiteId` | Guid |

### MediaItem

| Feld | Typ | Bemerkung |
|---|---|---|
| `Id` | Guid | |
| `DiveSiteId` | Guid, optional | ein Bild kann auch zu einem See gehören |
| `WaterBodyId` | int, optional | |
| `FillingStationId` | Guid, optional | Foto einer Füllstation (Story 016), mit FK. Ein Foto gehört zu einem Platz oder zu einer Station. Index mit `SortOrder` |
| `Section` | enum (string(20)) | Füllstationen: `Station` = 5, `PriceList` = 6, `Instructions` = 7 und `Approach`. Plätze: `Underwater` = 0, `Surroundings` = 1 (über Wasser), `Approach` = 2, `EntryPoint` = 3, `Hazards` = 4; siehe `dive-site.md`. Beim Upload gewählt, bei der Freigabe aus der Version übernommen. Der Snapshot einer Version speichert bei Plätzen die Zahl, bei Füllstationen den Namen: Werte und Namen nie ändern, neue Abschnitte nur hinten anhängen |
| `EntryPointId` | Guid, optional | FK `DiveSiteEntryPoint`, nur bei `Section = EntryPoint` |
| `Kind` | enum (string(20)) | `Photo`, `Video` (später). Die Tauchskizze ist kein Medium, sondern `DiveSite.Sketch` |
| `BlobPath` | string(300) | Ordner in Blob Storage (`{mediaId}`): `original.{ext}` nur in `media-pending`, Bildgrössen `{breite}.webp` in `media-pending` und nach der Freigabe in `media` |
| `Width`, `Height` | int | |
| `TakenAt` | DateOnly, optional | aus EXIF |
| `Depth` | int, optional | Aufnahmetiefe in m |
| `Photographer` | string(120) | Namensnennung, Pflicht |
| `PhotographerUrl` | string(300), optional | |
| `SourceUrl` | string(300), optional | z.B. Seite des Fotografen |
| `SortOrder` | int, optional | Position in der freigegebenen Version. `null`: Die freigegebene Version verwendet das Foto nicht (keine Galerie) |
| `UploadedBy` | string, optional | Konto. `null` nach Löschung |
| `UploadedAt` | DateTimeOffset | |
| `RightsConfirmed` | bool | Person hat die Rechte und die Nutzung mit Namensnennung bestätigt |
| `ChannelsAllowed` | bool | Das Foto darf auch in den Kanälen von tauchplaetze.ch erscheinen (Instagram, Story 009). Neue Uploads: ja, die Bestätigung schliesst es ein. Bestehende Fotos: nur eigene Fotos der Admins, sonst setzt die Moderation es nach der Zustimmung der Person |
| `IsPublic` | bool | `true`, sobald eine freigegebene Version das Bild verwendet. Vorher liegt das Bild im privaten Container `media-pending`. |

Bildlegende und Alternativtext pro Sprache in `MediaItemTranslation` (`Caption`, `AltText`, je string(300)). Die Zuordnung der Fotos einer Version steht in ihrem Snapshot (`media`: `mediaId`, `section`, `entryPointId`; `heroMediaId`). Leere Liste und leeres Titelbild fehlen im JSON, so bleibt der Hash alter Versionen gleich. Indizes: (`DiveSiteId`, `Section`, `SortOrder`), (`UploadedBy`, `UploadedAt`) für das Rate Limit. Konto löschen: private Fotos samt Dateien weg, öffentliche bleiben mit `UploadedBy = null` und dem Namen des Fotografen.

### ForecastRun

Ein Lauf des Prognose-Jobs.

| Feld | Typ | Bemerkung |
|---|---|---|
| `Id` | Guid | |
| `StartedAt`, `FinishedAt` | DateTimeOffset | |
| `Status` | enum | `Running`, `Succeeded`, `PartiallySucceeded`, `Failed`, `Aborted` (Host stoppte während des Laufs, seit 31.10.2026) |
| `SourceStatus` | nvarchar(max) | JSON: Status und Datenalter pro Quelle. Pro Call `source`, `key`, `ok`, `statusCode`, `error`, `durationMs` und seit 19.12.2026 `reused` (Antwort ohne Call aus den Rohdaten, `forecast.md`, «Seemodell wiederverwenden»). In älteren Läufen fehlt `reused` und gilt als `false` |
| `Sites` | int, optional | Plätze mit Prognose im Lauf. Leer bei Läufen vor dem 19.10.2026 |
| `RawDataPath` | string(300) | Ordner der Rohdaten in Blob Storage |

### DailyForecast

Eine Zeile pro Platz und Tag. PK: (`DiveSiteId`, `Date`).

| Feld | Typ | Bemerkung |
|---|---|---|
| `DiveSiteId` | Guid | |
| `Date` | DateOnly | Lokaltag |
| `DataLevel` | tinyint (0–3) | Datenstufe an diesem Tag |
| `DiveIndex` | decimal(3,1), optional | 0.0–10.0. `null` ohne Wasserdaten (Ausblick) oder ohne Wind |
| `ProfileSource` | enum, optional | `Model3d`, `Model1d`, `RiverStation`, `InSitu` (Phase 1) |
| `SurfaceTemperature` | decimal(4,1), optional | °C |
| `TemperatureAt10m`, `TemperatureAt20m`, `TemperatureAt30m` | decimal(4,1), optional | °C |
| `ThermoclineTop`, `ThermoclineBottom` | decimal(4,1), optional | m. Beide leer: durchmischt. Gespeichert, aber unplausibel (an der Oberfläche, dünner als 1 m, oder 0–0 m ohne Profil ab 1 m): Sprungschicht nicht bestimmt (`rules-1.7`) |
| `SecchiDepth` | decimal(4,1), optional | geschätzte Sichttiefe aus dem Satellit am Punkt der Quelle, m (Sentinel-3: Seemitte, Sentinel-2: Ufernähe) |
| `SecchiDepthShore` | decimal(4,1), optional | Secchi-Schätzung in Ufernähe (`rules-1.1`, Uferfaktor). Leer bei Rows von `rules-1.0`. |
| `SecchiObservedAt` | DateOnly, optional | Datum des Satellitenbilds |
| `ClaritySource` | enum, optional | `Sentinel2Shore` (Sentinel-2 in Ufernähe, ohne Uferfaktor) oder `Sentinel3Lake` (Sentinel-3 in der Seemitte, mit Uferfaktor), `rules-1.2`. Leer bei älteren Rows: dann Sentinel-3. |
| `VisibilityIndicator` | enum | `Unknown`, `Poor`, `Moderate`, `Good`, `VeryGood` |
| `VisibilityGoodBelow` | decimal(4,1), optional | ab dieser Tiefe besser (meist unter der Sprungschicht) |
| `WindBeaufort` | int, optional | Maximum im Tauchfenster 08–16 Uhr |
| `WindSpeedKmh` | decimal(4,1), optional | dasselbe Maximum in km/h |
| `WindGustsKmh` | decimal(4,1), optional | stärkste Böe im Tauchfenster, km/h |
| `WindDirection` | int, optional | Grad |
| `CurrentSpeed` | decimal(5,3), optional | stärkste Strömung im Tauchfenster, über 5–30 m gemittelt, in m/s (`forecast.md`, «Strömung»). Nur Seen mit 3D-Modell |
| `CurrentDirection` | int, optional | Richtung, in die die Strömung fliesst, Grad von Nord |
| `CurrentLevel` | enum, optional | `Calm`, `Noticeable`, `Strong` |
| `WeatherModel` | string(40), optional | Wettermodell, aus dem die Werte stammen (z.B. `meteoswiss_icon_ch1`, `meteoswiss_icon_ch2`) |
| `PrecipitationLast72h` | decimal(5,1), optional | mm, die 72 h vor dem Tag, ohne den Tag selbst |
| `PrecipitationOnDay` | decimal(5,1), optional | mm im Tauchfenster |
| `InflowDischargeRatio` | decimal(5,2), optional | aktueller Abfluss geteilt durch Median der letzten 30 Tage |
| `Turbidity` | decimal(6,1), optional | Trübung an der Flussstation, nur bei Flussplätzen |
| `AlgaeLevel` | enum | `Unknown`, `Low`, `Medium`, `High` |
| `ReasonCodes` | string(200) | z.B. `CalmLake,ClearBelowThermocline` (für Begründungstexte aus `.resx`) |
| `ModelVersion` | string(20) | z.B. `rules-1.0` |
| `ForecastRunId` | Guid | |
| `ComputedAt` | DateTimeOffset | |

### SiteWeatherOutlook

Das Wetter pro Stunde eines Platzes für die Grafik auf der Platzseite (`forecast.md`, «Wetter pro Stunde»). Eine Zeile pro Platz, jeder Lauf ersetzt sie. PK: `DiveSiteId` (FK `DiveSite`, Cascade Delete).

| Feld | Typ | Bemerkung |
|---|---|---|
| `DiveSiteId` | Guid | |
| `FromDate` | date | erste Stunde ist dieser Tag 00:00 Lokalzeit |
| `Hours` | nvarchar(max) | JSON-Array, 120 Stunden: `localTime`, `temperatureC`, `precipitationMm`, `sunshineMinutes`, `symbol` (Name des Enums `WeatherSymbol`), `isDay`, `windSpeedKmh`, `windGustsKmh`, `windDirection`. Leere Werte fehlen. |
| `ForecastRunId` | Guid | |
| `ComputedAt` | DateTimeOffset | |

JSON statt einer Zeile pro Stunde: Die Seite liest die Stunden immer zusammen, und ein Lauf schreibt so eine Zeile statt 120 pro Platz. Ein neues Symbol im Enum lässt alte Zeilen lesbar; ein Symbol entfernen bricht sie.

### HydroHour

Mittlerer Abfluss einer BAFU-Station pro Stunde (`forecast.md`, «Abfluss»). PK: (`StationId`, `Kind`, `Hour`). Index auf `Hour` für das Löschen.

| Feld | Typ | Bemerkung |
|---|---|---|
| `StationId` | string(20) | BAFU-Stationsnummer, ohne FK: Eine Station kann an mehreren Gewässern hängen. |
| `Kind` | enum als int (Teil des Primary Key) | `Measured` = 0 (gemessen), `Forecast` = 1 (Vorhersage des BAFU, nur Stunden nach dem letzten Messwert der Datei; eine neue Vorhersage ersetzt die alte der Station). Anders als die übrigen Enums als int gespeichert: Werte nie umordnen, neue nur hinten anhängen. |
| `Hour` | DateTimeOffset | Beginn der Stunde in UTC |
| `Discharge` | decimal(8,2) | m³/s. Die laufende Stunde hat das Mittel der Werte bis zum Import. |
| `ImportedAt` | DateTimeOffset | |

### HydroReading

Die neuesten Messwerte einer Station (Abfluss, Wassertemperatur). Eine Zeile pro Station, jeder Import überschreibt sie. PK: `StationId`.

| Feld | Typ | Bemerkung |
|---|---|---|
| `StationId` | string(20) | |
| `MeasuredAt` | DateTimeOffset | Zeit des 10-Minuten-Werts |
| `Discharge` | decimal(8,2) | m³/s |
| `DischargeThreeHoursBefore` | decimal(8,2), optional | Wert 3 h vor `MeasuredAt`, für den Trend |
| `Median30Days` | decimal(8,2), optional | Median der Stundenwerte der letzten 30 Tage |
| `Temperature` | decimal(4,1), optional | neueste Wassertemperatur in °C. `null`: Die Station misst keine Temperatur (nie 0). |
| `TemperatureMeasuredAt` | DateTimeOffset, optional | Zeit des Temperaturwerts |
| `ForecastIssuedAt` | DateTimeOffset, optional | Ausgabezeit der gespeicherten BAFU-Vorhersage. `null`: keine Vorhersage. |
| `ForecastOfficial` | bool, optional | `true`: aus `pqprevi-official` (kontrolliert), `false`: aus `pqprevi-unofficial` (nur automatisch gerechnet) |
| `ForecastFetchedAt` | DateTimeOffset, optional | letzter Abruf der Vorhersage, auch ohne Datei, für den Abstand von 3 Stunden |
| `ImportedAt` | DateTimeOffset | |

### LakeLevelReading

Der neueste Pegel einer Seestation und der übliche Bereich für einen Kalendertag (`forecast.md`, «Seepegel»). Eine Zeile pro Station, jeder Import überschreibt sie. PK: `StationId`.

| Feld | Typ | Bemerkung |
|---|---|---|
| `StationId` | string(20) | |
| `MeasuredAt` | DateTimeOffset | Zeit des 10-Minuten-Werts |
| `Level` | decimal(7,3) | m ü. M. |
| `NormDay` | date, optional | Kalendertag der Statistik |
| `NormLow` | decimal(7,3), optional | 5. Perzentil der langjährigen Tageswerte |
| `NormMedian` | decimal(7,3), optional | Median der langjährigen Tageswerte |
| `NormHigh` | decimal(7,3), optional | 95. Perzentil der langjährigen Tageswerte |
| `NormFetchedOn` | date, optional | letzter Abruf der Statistik, auch ohne Ergebnis. Ein Abruf pro Tag. |
| `ImportedAt` | DateTimeOffset | |

### WaterBodyConditions

Eine Zeile pro Gewässer und Tag für die Gewässerseite und die Seen-Übersicht. PK: (`WaterBodyId`, `Date`). Felder: `SurfaceTemperature`, `ClarityTrend` (enum `Rising`, `Stable`, `Falling`, `Unknown`), `LatestSecchiDepth` und `LatestSecchiDate` (aus dem Satellit am `WaterBody.SatellitePoint`), `WaterLevel` (Pegel in m ü. M., optional).

### Report

Meldung nach einem Tauchgang (`dive-site.md`, «Meldungen»). Tabelle `Reports`, Migration `DiveReports` (21.10.2026). Ersetzt den früheren Entwurf mit Sichtbändern pro Tiefe und anonymer Meldung mit `ClientHash`: Meldungen brauchen ein Konto (Entscheid Marc, 21.10.2026).

| Feld | Typ | Bemerkung |
|---|---|---|
| `Id` | Guid (v7) | |
| `DiveSiteId` | Guid | FK, Cascade |
| `Date` | DateOnly | Schweizer Kalendertag des Tauchgangs, höchstens 7 Tage zurück |
| `Visibility` | decimal(3,1) | Sicht in m, 0.5–30 in Schritten von 0.5 |
| `Temperature` | decimal(3,1), optional | °C, −2 bis 30 |
| `TemperatureDepth` | int, optional | m, nur mit `Temperature` |
| `Comment` | string(280), optional | reiner Text, eine Zeile |
| `CommentStatus` | enum | `None`, `Pending`, `Approved`. Öffentlich nur `Approved` |
| `AuthorId` | string, optional | `null` nach Löschung des Kontos (dann auch kein Kommentar) |
| `CreatedAt`, `UpdatedAt` | DateTimeOffset | |
| `HiddenAt`, `HiddenBy` | optional | ausgeblendet durch die Moderation |
| `ForecastIndex` | decimal(3,1), optional | Index der Prognose für Platz und Tag beim Melden, für das Sichtmodell |
| `ForecastModelVersion` | string(20), optional | `ModelVersion` dieser Prognose |

Eindeutig: (`DiveSiteId`, `AuthorId`, `Date`) für Zeilen mit Autor. Eine zweite Meldung ersetzt die erste.

### MachineTranslation

Eine bezahlte maschinelle Übersetzung der Texte eines Platzes (`cms.md`, «Automatisch übersetzen»). Tabelle `MachineTranslations`, Migration `MachineTranslations` (22.10.2026). Cache, Zähler für Tageslimit und Monatsbudget, Beleg für `IsMachineTranslated`.

| Feld | Typ | Bemerkung |
|---|---|---|
| `Id` | Guid (v7) | |
| `RequestedBy` | string, optional | Konto. `null` nach Löschung des Kontos |
| `CreatedAt` | DateTimeOffset | |
| `SourceCulture`, `TargetCulture` | char(2) | |
| `SourceHash` | char(64) | SHA-256 von Quelltext, Sprachen, Modell und Prompt-Version. Schlüssel des Cache |
| `ResultHash` | char(64) | SHA-256 der übersetzten Felder mit Zielsprache |
| `ResultJson` | string | übersetzte Felder als JSON |
| `Model` | string(60) | Modell und Prompt-Version |
| `InputTokens`, `OutputTokens` | int | aus der Antwort, für das Budget |

Eine unbrauchbare Antwort hat `SourceHash` und `ResultHash` aus Nullen und `ResultJson` `{}`. Sie zählt für Limit und Budget, ist aber weder Cache noch Beleg.

### FillingStation (Story 016)

Ersetzt das geplante `DiveShop` (Entscheid Marc, 22.12.2026). Es gibt keine bezahlten Einträge (`vision.md`, «Finanzierung»).

`FillingStations`:

| Feld | Typ | Bedeutung |
|---|---|---|
| `Id` | Guid | |
| `Slug` | string(200), eindeutig | aus dem Namen des SUSV, bei Gleichheit mit `-2` … Bleibt fest, auch nach einem neuen Namen |
| `Name` | string(200) | |
| `Operator` | string(20) | `Shop`, `Club`, `Other` |
| `HasOutdoorFilling` | bool | Aussenfüllanlage |
| `Access` | string(20) | `Unknown`, `Public`, `MembersOnly` |
| `MembershipUrl` | string(500)? | Seite «Mitglied werden» |
| `Location` | geography | |
| `PostalCode`, `Locality` | string(10)?, string(100)? | PLZ und Ort |
| `Canton` | char(2)? | von swisstopo zur Koordinate, `null` ausserhalb der Schweiz |
| `WebsiteUrl`, `PriceListUrl` | string(500)? | |
| `FillingPlan`, `ShopPlan` | JSON (nvarchar(max)), optional | Öffnungszeiten in fester Form (`OpeningHours`): `alwaysOpen`, `week` (Wochentag mit bis zu 4 Zeitfenstern, 00:00 als Ende heisst Mitternacht), `exceptions` (von, bis, Zeitfenster; leer heisst geschlossen; höchstens 40, ohne Überschneidung). Teil der Version. Leer: nicht erfasst |
| `ContactUrl` | string(500)? | Kontaktseite. Schliesst `Email` und `Phone` aus |
| `Email`, `Phone` | string(200)?, string(30)? | Nur Angaben, die der Betreiber selbst veröffentlicht. Öffentlich erst auf Klick. Ein Telefon des SUSV steht nur in `SusvPhone`. Vor dem 25.12.2026 übernommene Nummern bleiben in `Phone` (Entscheid Marc, 25.12.2026) |
| `SusvId` | int?, eindeutig | Nummer des Eintrags beim SUSV |
| `OsmId` | string(30)? | Objekt in OpenStreetMap, etwa `node/123`. Die Seite der Station nennt dann «© OpenStreetMap-Mitwirkende, ODbL» |
| `SusvName`, `SusvLocality`, `SusvWebsiteUrl`, `SusvAccess` | | Stand des SUSV beim letzten Abgleich. Weicht ein Feld der Station davon ab, hat die Redaktion es geändert: Vermerk «Grundlage: SUSV», und der Abgleich überschreibt es nicht. |
| `SusvLocation`, `SusvPostalCode`, `SusvPhone`, `SusvOperator`, `SusvNitrox`, `SusvOutdoorFilling` | | Ebenso Stand des SUSV, nur für den Abgleich, ohne Wirkung auf den Vermerk. Eine neue Koordinate leert den Kanton, der nächste Lauf fragt swisstopo neu. |
| `SusvSyncedAt` | datetimeoffset? | letzter Abgleich, der den Eintrag fand. Ohne Abgleich seit dem letzten Montag ist der nächste Lauf fällig, auch an einem anderen Tag |
| `SusvMissedRuns`, `SusvRemovedAt` | byte, datetimeoffset? | wie bei `SusvEntry` |
| `SusvAttributionRemoved` | bool | Vermerk entfernt, nur Admin |
| `Status` | string(20) | `Draft` (noch keine freigegebene Version, etwa ein neuer Eintrag des SUSV), `Published`, `Archived` (offline oder verworfen). Bis 23.12.2026 gab es nur `Hidden`: Die Migration macht daraus mit `SusvId` einen Entwurf, sonst archiviert |
| `IsInitialStock` | bool | Erstbestand. Gilt im Echolot und auf Instagram nicht als neue Station |
| `FirstPublishedAt` | datetimeoffset? | erste Freigabe |
| `FirstDescribedAt` | datetimeoffset? | Freigabe der ersten Version mit Angaben zum Füllen (`cms.md`, «Erste Beschreibung»). Bleibt danach unverändert. Für Echolot und Instagram |
| `CheckedAt` | date? | letzte Prüfung von Preisen und Zeiten |
| `HeroMediaId` | Guid? | Titelbild, ein `MediaItem` der Station (ohne FK, Teil der Version) |
| `CreatedAt`, `UpdatedAt`, `RowVersion` | | |

**Erstbestand:** `Features/FillingStations/Seed/filling-stations.json`, nur in eine leere Tabelle (`SeedFillingStations`, beim Start). Bereinigt aus SUSV und OSM am 22.12.2026 (Story 016). Die Felder `Susv*` halten den Stand des SUSV bei der Bereinigung, `SusvSyncedAt` bleibt leer: Der erste Abgleich läuft sofort und bringt Texte. Verworfene Einträge liegen archiviert im Seed. Keine Telefonnummern, keine E-Mail-Adressen.

`FillingStationGases`: Schlüssel (`StationId`, `Gas`), `Gas` string(20) (`Air`, `Nitrox`, `Trimix`, `Oxygen`, `Argon`), `Price` string(200)? als Text auf Deutsch, dazu `PriceEn`, `PriceFr` und `PriceIt`. Eine Row heisst: Das Gas gibt es.

`FillingStationTranslations`: Schlüssel (`StationId`, `Culture`). `SusvDescription` und `SusvDetailUrl` aus dem SUSV, dazu `FillingHours`, `ShopHours`, `AccessDetails`, `Requirements`, `Instructions`, `Directions` (je string(4000)?, einfaches Markdown wie die Texte der Plätze). Der Text des SUSV und die Preise bleiben reiner Text. Fehlt ein Text in der Sprache der Seite, gilt der deutsche. `IsMachineTranslated` wie bei den Plätzen.

`FillingStationRevisions`: eine Version einer Station, mit denselben Spalten wie `DiveSiteRevisions` (gemeinsame Basisklasse `Revision`) und denselben Regeln (`RevisionFlow`). Eigene Tabelle statt einer gemeinsamen (Entscheid Marc, 23.12.2026): Die Migration fügt nur hinzu, und jede Version gehört durch den Fremdschlüssel sicher zu einer Station. Was über ein ganzes Konto geht (Limite, Sperre, Auskunft, Löschung), liest `AccountRevisions` aus beiden Tabellen. Zusätzlich:
- `Origin` string(20): `Account`, `InitialStock` oder `Susv`. Ohne Person nennt sie die Herkunft.
- `ConfirmsCheck` bool: Preise und Zeiten sind geprüft. Die Freigabe setzt `CheckedAt` auf den Tag der Version.

Der Inhalt liegt in Blob Storage (`revisions/stations/{stationId}/{revisionId}.json`, `FillingStationSnapshot`). Slug, Kanton, `CheckedAt` und die Felder `Susv*` sind nicht dabei. Stationen aus der Zeit vor den Versionen bekommen Version 1 beim Start der App (`BackfillFillingStationRevisions`).

Der Stand des Abrufs der Websites kommt mit Etappe 4 der Story.

### BuddyGroup (Phase 1)

`Id`, `NameDe/En/Fr/It`, `WhatsAppUrl`, Zuordnung zu Gewässern (n:m `BuddyGroupWaterBodies`).

### Benutzer

ASP.NET Core Identity im selben `DbContext`. Rollen: `Contributor`, `Moderator`, `Admin` (`cms.md`). Besucher brauchen kein Konto. Ein Konto braucht nur, wer beiträgt.

`AspNetUserPasskeys` (Identity, Schema-Version 3): `CredentialId` (varbinary(1024), Schlüssel), `UserId` (FK, Löschen mit dem Konto), `Data` (JSON: Name, öffentlicher Schlüssel, Zähler, Datum). Regeln: `cms.md`, «Passkeys». Die Schema-Version 3 würde bestehende Spalten von Identity verengen. Die Konfiguration behält ihre Länge bei.

Zusätzliche Felder am Benutzer:

| Feld | Typ | Bemerkung |
|---|---|---|
| `DisplayName` | string(60) | Pseudonym erlaubt, eindeutig |
| `ShowNamePublicly` | bool | Einwilligung, den Anzeigenamen öffentlich in der History und bei Meldungen zu zeigen. Standard `false` |
| `PreferredCulture` | string(2) | Sprache des CMS und der Mails, Ziel von `/`. Ändert sich im Profil und beim Sprachwechsel im Kopf der Seite |
| `BlockedAt`, `BlockedBy` | optional | Konto gesperrt |
| `CreatedAt` | DateTimeOffset, optional | Registrierung oder Anlage. Leer bei Konten vor dem 19.10.2026 |
| `LastSignInAt` | DateTimeOffset, optional | Letzte erfolgreiche Anmeldung, gesetzt von `SignIn`. Ohne IP-Adresse und Gerät |

## Inhaltspaket

Austausch der öffentlichen Inhalte von Prod nach lokal (ADR-011). ZIP mit JSON (camelCase, Enums als Text):

| Eintrag | Inhalt |
|---|---|
| `manifest.json` | `formatVersion` (1), `createdAt`, `source` (`PublicSite:BaseUri`), Zahl der Gewässer, Plätze, Fotos |
| `water-bodies.json` | Gewässer mit Slug, Namen, Typ, Mittelpunkt, Satellitenpunkt, Schlüsseln von Alplakes, `isActive`, Stationen des BAFU und `profile` (Grund, «bekannt für» in vier Sprachen; fehlt in älteren Paketen) |
| `dive-sites/{id}.json` | Platz (höchstens 50 MB entpackt, wie jede JSON-Datei): `id`, Gewässer als Slug, `status` (Published, Archived), `oldSlugs`, `content` im Format der Versionen (`DiveSiteRevision`, inkl. Einstiege, Skizze, Hinweise, weitere Namen, Zuordnung der Medien, Titelbild) |
| `photos.json` | Öffentliche Fotos der Plätze: Id, Platz, Bereich, Einstieg, Art, Grösse, Aufnahmedatum, Tiefe, Fotograf, Links, Reihenfolge, Legende und Alternativtext pro Sprache |
| `photos/{id}/{breite}.webp` | Öffentliche Bildgrössen, höchstens 20 MB je Datei. Keine Originale. Fehlt eine Grösse, übernimmt der Import das Foto nicht |

Nicht im Paket: Einträge des SUSV (der lokale Job holt sie selbst), Konten, Autoren, Uploader, Kommentare der Versionen, offene oder abgelehnte Vorschläge, Entwürfe, private Fotos, Mails, Prognosen.

### WaterBodyDailyIndex

Der Median des Index eines Gewässers an einem Tag, für «Jahr über Jahr» (`forecast.md`, «Verlauf»). PK: `(WaterBodyId, Date)` (FK `WaterBody`, Cascade Delete). Jeder Prognose-Lauf schreibt den Tag (Upsert). Die Neuberechnung baut alle vergangenen Tage neu auf.

| Feld | Typ | Bemerkung |
|---|---|---|
| `WaterBodyId` | int | |
| `Date` | date | Lokalzeit |
| `MedianIndex` | decimal(3,1) | Median der Plätze mit Index; bei gerader Zahl das Mittel der beiden mittleren |
| `Sites` | int | Plätze mit Index an diesem Tag |
| `ModelVersion` | nvarchar(20) | Regel der Tagesprognosen; bei gemischten die neueste |

Ohne Platz mit Index gibt es für den Tag keine Zeile (nie 0).

## Indizes

- `DiveSites.Location`: Spatial Index.
- `DiveSites (WaterBodyId, Status)`.
- `DiveSiteEntryPoints (DiveSiteId, SortOrder)`.
- `DiveSiteNotices (DiveSiteId, SortOrder)`.
- `ShippingFeatures.Geometry`: Spatial Index. `ShippingFeatures (Source, SourceKey)` eindeutig.
- `SusvEntries (SourceId, Topic)` eindeutig, `SusvEntries (ReviewStatus)` für die Moderation, `SusvEntrySites (DiveSiteId)` für die Platzseite.
- `MediaItems (DiveSiteId, Section, SortOrder)`.
- `DailyForecasts (Date, DiveIndex DESC)` für die Rangliste.
- `HydroHours (Hour)` für das Löschen nach 30 Tagen.
- `MachineTranslations (SourceHash)` für den Cache, `(ResultHash)` für den Beleg, `(RequestedBy, CreatedAt)` für das Tageslimit, `(CreatedAt)` für das Monatsbudget.
- Tabellen der Analyse: Schlüssel mit `Date` vorne, kein weiterer Index.
- `Reports (DiveSiteId, Date)` für die Platzseite, `Reports (DiveSiteId, AuthorId, Date)` eindeutig für Zeilen mit Autor, `Reports (AuthorId, CreatedAt)` für die Grenze pro Tag, `Reports (CommentStatus)` für die Moderation.

## Aufbewahrung

- `DailyForecasts`: 2 Jahre in SQL. Danach nur noch als Rohdaten in Blob Storage.
- `WaterBodyDailyIndexes`: unbegrenzt. Rund 30 000 Zeilen pro Jahr (80 Gewässer × 365 Tage), unter 1 MB.
- `SusvEntries`: solange die Quelle den Eintrag führt. 30 Tage nach `RemovedAt` löscht der Import den Eintrag mit Übersetzungen und Zuordnungen.
- `HydroHours`: 30 Tage. Jeder Import löscht ältere Stunden. Die Rohdaten bleiben in Blob Storage.
- Tabellen der Analyse: unbegrenzt. Höchstens etwa 1'000 Rows pro Tag (meist Plätze), rund 55 MB pro Jahr. Wird es eng, fassen wir ältere Tage zu Monaten zusammen (Story 011). Ausnahme: `UsageMinutes` nur 48 Stunden (Story 012).
- Rohdaten in Blob Storage: unbegrenzt (Trainingsdaten für Phase 2). Lifecycle-Regel: nach 90 Tagen in die Cool-Stufe.
