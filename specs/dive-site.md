# Tauchplatz-Inhalte

Diese Spec beschreibt die redaktionellen Angaben zu einem Tauchplatz. Die Prognose steht in `forecast.md`. Die Felder stehen in `datastructure.md`.

## Grundsatz

Alle Angaben in dieser Spec sind optional (Verzeichnis zuerst, siehe `cms.md`). Ein Platz ohne diese Angaben nimmt trotzdem an der Prognose teil. Die Seite zeigt nur Abschnitte mit Inhalt.

## Übersicht

| Angabe | Bewertung 1–5 | Text | Bilder | Koordinate |
|---|---|---|---|---|
| Schwierigkeit | ja | – | – | – |
| Steilwand | ja | – | – | – |
| UW-Leben | ja | – | – | – |
| Wracks und Gegenstände | ja | – | – | – |
| Strömung | ja | – | – | – |
| Umgebung (ausserhalb des Wassers) | ja | ja | ja | – |
| Anfahrt und Parkplatz | – | ja | ja | – |
| Einstiege (einer oder mehrere) | – | ja, pro Einstieg | ja, pro Einstieg | ja, pro Einstieg |
| Unter Wasser | – | ja | ja | – |
| Gefahren | – | ja | ja | – |
| Restaurants und Toiletten | – | ja | – | – |

Texte sind übersetzbar (Deutsch Pflicht, sobald ein Text erfasst ist; EN, FR, IT optional). Bilder sind `MediaItem` mit Fotograf, Legende und Alternativtext pro Sprache.

## Bewertungen

Jede Bewertung ist eine ganze Zahl von 1 bis 5 oder leer. Leer heisst «nicht bewertet». Leer heisst nicht «0» oder «keine».

Die Skalen haben zwei Richtungen:

- **Stufe** (Schwierigkeit, Strömung): höher heisst anspruchsvoller. Die Seite zeigt eine Stufe, keine Sterne.
- **Qualität** (Steilwand, UW-Leben, Wracks und Gegenstände, Umgebung): höher heisst mehr oder schöner. Die Seite zeigt Punkte (z.B. ●●●○○).

Die Seite zeigt immer auch die Zahl und den Kurztext der Stufe (Barrierefreiheit, siehe `ux.md`). Die Kurztexte stehen in `DiveSiteStrings.resx` (`Rating_{Scale}_{Value}`, z.B. `Rating_Current_3`).

### Schwierigkeit (`DifficultyRating`)

| Wert | Kurztext | Bedeutung |
|---|---|---|
| 1 | sehr einfach | Flacher Einstieg, geringe Tiefe, keine Strömung. Geeignet für Ausbildung. |
| 2 | einfach | Einfacher Einstieg. Interessante Teile in moderater Tiefe. |
| 3 | mittel | Einstieg oder Tiefe verlangt Erfahrung. Orientierung nötig. |
| 4 | anspruchsvoll | Grosse Tiefe, Strömung oder schwieriger Einstieg. Nur mit Erfahrung. |
| 5 | sehr anspruchsvoll | Mehrere Erschwernisse zusammen. Nur für Erfahrene mit guter Planung. |

Filter und Tags fassen die Werte zusammen: 1–2 = Einsteiger, 3 = Fortgeschrittene, 4–5 = Erfahrene (Begriffe aus `ubiquitous-language.md`).

### Steilwand (`WallRating`)

| Wert | Kurztext | Bedeutung |
|---|---|---|
| 1 | flach | Flacher Grund, kein Gefälle. |
| 2 | Hang | Sanfter Hang. |
| 3 | steiler Hang | Steiler Hang mit einzelnen Wandstücken. |
| 4 | Wand | Wand über eine längere Strecke. |
| 5 | Steilwand | Senkrechte oder überhängende Wand in grosse Tiefe. |

Ab Wert 3 zeigt die Seite den Tag «Wand».

### UW-Leben (`MarineLifeRating`)

| Wert | Kurztext | Bedeutung |
|---|---|---|
| 1 | kaum | Kaum Fische oder Pflanzen. |
| 2 | wenig | Einzelne Fische, wenig Bewuchs. |
| 3 | typisch | Typisch für den See (z.B. Barsche, Hechte, Krebse, Pflanzen). |
| 4 | reich | Viele Fische, dichter Bewuchs. |
| 5 | herausragend | Schwärme, grosse Fische oder seltene Arten regelmässig. |

### Wracks und Gegenstände (`WrecksRating`)

| Wert | Kurztext | Bedeutung |
|---|---|---|
| 1 | keine | Keine Wracks, keine Gegenstände. |
| 2 | einzelne | Einzelne kleine Gegenstände. |
| 3 | einige | Mehrere Gegenstände oder ein kleines Wrack. |
| 4 | sehenswert | Ein bekanntes Wrack oder viele Gegenstände (z.B. Statuen). |
| 5 | herausragend | Grosses Wrack oder aussergewöhnliche Objekte. Der Hauptgrund für den Tauchgang. |

Ab Wert 2 zeigt die Seite den Tag «Wrack» (Entscheid Marc, 13.12.2026: alles über «keine»).

### Strömung (`CurrentRating`)

| Wert | Kurztext | Bedeutung |
|---|---|---|
| 1 | keine | Keine Strömung. |
| 2 | schwach | Selten und schwach spürbar. |
| 3 | mässig | Oft spürbar. Tauchgang gegen die Strömung beginnen. |
| 4 | stark | Stark, je nach Wasserstand. Planung und Erfahrung nötig. |
| 5 | sehr stark | Fluss oder Mündung. Nur mit Erfahrung im Strömungstauchen. |

Die Bewertung beschreibt die übliche Lage. Der aktuelle Abfluss kommt aus der Prognose (`forecast.md`).

### Umgebung (`SurroundingsRating`)

| Wert | Kurztext | Bedeutung |
|---|---|---|
| 1 | karg | Strasse, Industrie oder kaum Platz zum Umziehen. |
| 2 | einfach | Zweckmässig, wenig Aufenthaltsqualität. |
| 3 | angenehm | Platz zum Umziehen und Verweilen. |
| 4 | schön | Wiese, Badeplatz oder schöne Aussicht. |
| 5 | herausragend | Landschaft, die allein den Ausflug lohnt. |

## Erstbewertung

Viele Plätze haben keine Bewertung und fallen darum bei jedem Filter weg. Die Seite `/admin/erstbewertung` (`cms.md`, Story 015) schlägt Werte vor. Die Moderation prüft sie und übernimmt sie als freigegebene Version. Die Schätzung nutzt nur eigene Daten: das Gewässer und das Höhenraster der 3D-Ansicht (swissBATHY3D, `data-sources.md`).

| Bewertung | Regel | Vorausgewählt |
|---|---|---|
| Schwierigkeit | Fluss: 4. See mit Raster: 4, wenn 30 m Tiefe höchstens 12 m vom Platz liegt; 3 bis 40 m oder mit mindestens 5 % steilem Grund; sonst 2. See ab 1000 m ü. M. (Höhentauchen, nicht «Bergsee» ab 700 m): mindestens 3, auch ohne Raster. See ohne Raster unter 1000 m: kein Vorschlag. | ja |
| Steilwand | See mit Raster: 4 ab 5 % steilem Grund, 3 ab 1 %, sonst 2. | ja |
| Strömung | Fluss: 4. See: 1. | ja |
| Wracks | 3, wenn Name oder Beschreibung «Wrack» enthält (DE, EN, FR, IT). | nein (ausser aus dem Wissen von Claude) |
| Höhle | wenn Name oder Beschreibung «Höhle» oder «Grotte» enthält. | nein (ausser aus dem Wissen von Claude) |

- **Steiler Grund:** Anteil des Seegrunds zwischen 3 und 60 m Tiefe im Umkreis von 150 m um den Platz, der mindestens 45° steil ist (gemessen über 4 m).
- **Geprüft** am 13.12.2026 an den 47 bewerteten Plätzen mit Raster: Die Schwierigkeit stimmte bei rund 70 % genau, sonst lag sie eine Stufe daneben. Typische Abweichung: Plätze mit Objekten in der Tiefe an sanftem Grund bekamen 2 statt 3. Die Steilwand liegt oft eine Stufe zu tief, wenn die Wand kurz ist.
- **Wissen von Claude:** Für 16 bekannte Plätze, bei denen die Regel nichts weiss oder danebenliegt (Wracks, Höhlen, Altarme ohne Strömung, Engstellen), stehen Werte mit Begründung in `Features/Editorial/Seed/rating-knowledge.json` (Entscheid Marc, 13.12.2026). Sie ersetzen den Vorschlag der Regel für dasselbe Feld, erscheinen als «Wissen von Claude: …» und sind vorausgewählt, auch Wrack und Höhle; ausgenommen Einträge mit `unsure`. Die Moderation prüft sie wie alle Vorschläge.
- Die Schätzung überschreibt nie einen Wert. Umgebung und UW-Leben schätzt sie nicht.

## Auch bekannt als

Viele Plätze haben mehrere Namen, z.B. Steinrad, auch «Grosser Parkplatz» oder «Seeterrasse» (`DiveSiteContent.OtherNames`).

- Höchstens 5 weitere Namen, je höchstens 80 Zeichen, keiner doppelt und keiner gleich wie der Name (ohne Gross-/Kleinschreibung). Sonst Fehler `InvalidOtherNames`.
- Getrimmt, leere fallen weg. Teil der Version. Eigennamen, nicht übersetzt.
- Die Suche im Verzeichnis findet einen Platz auch über die weiteren Namen.
- Platzseite: unter dem Namen «auch bekannt als …». Verzeichnis: dezent neben dem Namen.
- Erstbestand aus OSM `alt_name` (`data-sources.md`, «OpenStreetMap»).

## Einstiege und Orte

Ein Platz hat null, einen oder mehrere Einstiege und Orte (`DiveSiteEntryPoint`). Die Redaktion erfasst sie im selben Tab.

- Jeder Eintrag hat eine Koordinate (Pin auf der Karte).
- Art: Wege ins Wasser (`EntryAndExit`, `Entry`, `Exit`) oder Orte an Land (`Parking`, `Toilet`, `FlagHolder`). Ein Flaggenhalter ist ein fester Halter für die Taucherflagge «A» (Entscheid Marc, 25.11.2026). Weitere Orte an Land kommen als neue Art dazu.
- Optional: Name (z.B. «Treppe beim Bootshaus»), Beschreibung, Bilder.
- Die Reihenfolge legt die Redaktion fest. Der erste Einstieg ist der Hauptzugang.
- Für die Ausbaustufe zählt nur ein beschriebener Weg ins Wasser, kein Parkplatz, keine Toilette und kein Flaggenhalter.
- Karte: Einstiege als Punkt, Parkplatz als blaues Schild «P», Toilette als Schild «WC», Flaggenhalter als Flagge «A» (weiss und blau, mit Kontur, ohne Schild), alle mit Name und Art beschriftet.
- `DiveSite.Location` bleibt die Position für Prognose und Karte. Ohne Einstieg zeigt die Karte nur diese Position.

## Hinweise

Ein Platz kann wichtige Hinweise haben (`DiveSiteNotice`, Entscheid Marc, 18.10.2026). Beispiele: «Tauchplatz ist bis 1.4.2027 gesperrt», «Parkplatz bis Sommer 2028 nicht zugänglich».

| Art | Code | Bedeutung | Farbe |
|---|---|---|---|
| Info | `Info` | gut zu wissen | `--color-notice-info` (Glacier-Cyan) |
| Warnung | `Warning` | Einschränkung, Tauchen möglich | `--color-notice-warning` (Signal-Orange) |
| Sperrung | `Closure` | am Platz nicht tauchen | `--color-notice-closure` (Korallenrot) |

- Text pro Sprache, höchstens 500 Zeichen. Deutsch ist Pflicht. Fehlt eine Übersetzung, erscheint der deutsche Text.
- Optional ein Zeitraum: «gültig ab» und «gültig bis» (inklusive, Schweizer Zeit), dazu «jedes Jahr» (nur mit beiden Daten, es zählen Tag und Monat, auch über den Jahreswechsel). Ein unscharfes Ende («bis Sommer 2028») steht im Text, das Datum bleibt leer.
- **Anzeige nach Zeitraum** (Entscheid Marc, 27.11.2026). Wer plant, soll auch eine Einschränkung sehen, die heute nicht gilt, aber kleiner:

  | Lage | Anzeige |
  |---|---|
  | gilt heute | Banner unter dem Hero (`ux.md`, «Tauchplatzseite», Abschnitt 2) |
  | beginnt in den nächsten 14 Tagen | schmale Zeile unter dem Hero, ohne Banner: «Ab 15.10. gesperrt · bis 15.12.» |
  | später, oder ausserhalb des Zeitraums «jedes Jahr» | kleine Zeile im Abschnitt «Lage und Einstiege»: «Jedes Jahr 15.10.–15.12. gesperrt» oder «Vom 01.06.2027 bis 30.06.2027: Warnung», der Text zum Aufklappen |
  | vorbei, ohne «jedes Jahr» | unsichtbar |

  Der Wechsel zwischen den Stufen braucht keine neue Version. Ein Zeitraum «jedes Jahr» ist nie vorbei.
- Die Prognose markiert jeden Tag, an dem eine Sperrung gilt, mit «Gesperrt» (`forecast.md`, «Sperrung»).
- Hinweise sind Teil des Inhalts: Mitwirkende schlagen sie vor, Moderatoren geben sie frei (ADR-008).
- Eine gültige Sperrung nimmt den Platz an diesem Tag aus «Beste Wahl» und Rangliste (`forecast.md`). Verzeichnis und Platzseite zeigen ihn weiter.
- Mehrere Hinweise: schwerster zuerst (Sperrung, Warnung, Info), sonst in der Reihenfolge der Redaktion.

## SUSV und Schifffahrt

Einschränkungen und Projekte des SUSV sowie die Regeln zur Schifffahrt stehen in den Stories 002 bis 005 (`stories/`). Sie sind kein Inhalt der Redaktion: nicht Teil der Version, ohne Wirkung auf die Ausbaustufe. Eine gültige Sperrung des SUSV wirkt wie eine Sperrung der Redaktion. Eine Einschränkung des SUSV mit Zeitraum erscheint nach denselben Stufen wie ein Hinweis («Anzeige nach Zeitraum»).

## Tauchskizze

Die Tauchskizze (`SiteSketch`) zeigt den Platz unter Wasser. Alle Skizzen sehen gleich aus, darum zeichnet die Redaktion sie im CMS und lädt kein Bild hoch.

- **Erfassen:** Tab «Skizze» im CMS. Karte (Landeskarte oder Luftbild) mit Tiefenlinien. Art oben wählen, dann auf die Karte klicken: ein Klick setzt ein Symbol, Linien und Flächen entstehen Punkt für Punkt und enden mit Doppelklick oder «Fertig». Ein Klick auf ein Element wählt es: Punkte lassen sich ziehen, dazu Art (gleiche Form), Tiefe und Beschriftung pro Sprache. Escape bricht ab.
- **Speichern:** als Teil der Version (`DiveSiteContent.Sketch`), mit Vorschlag und Freigabe wie bei allen Inhalten. Die Tabelle hält die aktuelle Skizze als JSON (`DiveSite.Sketch`, `datastructure.md`).
- **Symbole (Punkte):** Skulptur, Baumstamm, Wrack, Gegenstand, Felsblock, Besonderheit (frei benannt), Gefahr. Einstiege und Orte kommen aus «Einstiege und Orte».
- **Linien:** Steilwand, Kante, Tauchroute, Leine. **Flächen:** Pflanzenfeld, Bojenfeld (`MooringField`, Entscheid Marc, 24.11.2026: Für Bojenfelder gibt es keine schweizweiten Daten, darum zeichnet die Redaktion sie ein; `stories/005-tauchen-und-schifffahrt.md`).
- **Regeln:** höchstens 200 Elemente, je höchstens 200 Punkte, alle Punkte höchstens 2 km vom Platz, Tiefe 0 bis 200 m, Beschriftung bis 80 Zeichen. Die Art legt die Form fest (Punkt genau 1, Linie ab 2, Fläche ab 3 Punkten). Sonst Fehler `InvalidSketch`.
- **Beschriftung:** in der Sprache der Seite, sonst Deutsch, sonst der Name der Art. Mit Tiefe «Madonna · 12 m».
- **Tiefe:** Tiefenlinien aus swissBATHY3D, wo vorhanden (22 Seen), alle 5 m bis 40 m, dazu 50 und 60 m. Sie entstehen einmalig mit `tools/bathymetry/contours.cs` und liegen als statische Kacheln bei der App (`data-sources.md`, «Tiefenlinien»). Sonst Tiefenangaben von Hand an Symbolen und Linien.
- **Darstellung:** Auf der Platzseite liegt die Skizze als Ebene «Skizze» auf der Karte «Lage und Einstiege», die Tiefenlinien als Ebene «Tiefenlinien». Beide sind an und lassen sich abschalten. Darunter «Skizze, nicht zur Navigation». Gleiche Zeichnung im CMS und auf der Seite (`wwwroot/js/sketch.js`, Tokens in `design-system.md`).

## Bilder pro Abschnitt

Jedes Bild eines Platzes gehört zu genau einem Abschnitt (`MediaItem.Section`): `Underwater`, `Surroundings`, `Approach`, `EntryPoint`, `Hazards`. Bilder eines Einstiegs können zusätzlich auf den Einstieg verweisen (`EntryPointId`, optional). Das Hero-Foto ist meist ein Bild aus `Underwater`.

## Darstellung auf der Tauchplatzseite

Reihenfolge der Abschnitte siehe `ux.md`. Kurz:

1. Hero mit der Symbolleiste (`stories/006-symbole-der-plaetze.md`).
2. Gültige Hinweise und Einschränkungen des SUSV als Banner, schwerster zuerst. Die übrigen Einträge des SUSV stehen im Abschnitt ihres Themas (`stories/004-susv-projekte-nach-thema.md`).
3. Tauchbedingungen und Prognose.
4. Bewertungen als kompakter Block (nur bewertete Skalen).
5. Unter Wasser: Text und Galerie.
6. Gefahren: Text und Bilder. Gut sichtbar, nicht eingeklappt.
7. Einstiege: Karte mit allen Pins, pro Einstieg Text und Bilder.
8. Anfahrt und Parkplatz, Umgebung, Restaurants und Toiletten.

## Meldungen

Eine Meldung (`Report`) ist die Beobachtung einer Person nach einem Tauchgang: Sicht, Temperatur, Datum, optional ein Satz. Sie zeigt anderen, wie es wirklich war, und neben der Prognose, ob die Prognose stimmte. Später sind Meldungen Trainingsdaten für das eigene Sichtmodell (`roadmap.md`, Phase 2). Entscheid Marc, 21.10.2026: aus Phase 1 vorgezogen. Meldungen fliessen nicht in den Index (`vision.md`: Prognose aus Daten, nicht aus Meldungen).

### Inhalt

| Feld | Pflicht | Regel |
|---|---|---|
| Platz | ja | ein veröffentlichter Platz |
| Datum des Tauchgangs | ja | Schweizer Kalendertag, heute oder bis 7 Tage zurück, nie in der Zukunft. Standard: heute |
| Sicht | ja | 0.5 bis 30 m, in Schritten von 0.5 m |
| Temperatur | nein | −2 bis 30 °C, eine Dezimale |
| Tiefe der Temperatur | nein | 0 bis 100 m, ganze Meter, nur mit Temperatur |
| Kommentar | nein | reiner Text, höchstens 280 Zeichen, eine Zeile. Wird nie zu einem Link |

Für das Sichtmodell speichert der Core dazu Autor, Zeitpunkt sowie Index und `ModelVersion` der Prognose für diesen Platz und Tag, falls es eine gibt.

### Wer darf melden

- Nur mit Konto: angemeldet, E-Mail bestätigt, nicht gesperrt. Ohne Anmeldung führt «Tauchgang melden» zur Anmeldung und danach zurück zum Formular.
- **Eine Meldung pro Konto, Platz und Tag.** Eine zweite ersetzt die eigene. Ein doppelter Klick erzeugt keine zweite Meldung.
- **Höchstens 10 Meldungen pro Konto und Kalendertag** (Zeitpunkt der Meldung). Dazu ein Rate Limit pro Client wie bei den Konto-Formularen.

### Sichtbarkeit

- **Sofort öffentlich:** Datum, Sicht, Temperatur, Tiefe. Zahlen lassen sich nicht für Spam oder Links missbrauchen.
- **Kommentar erst nach Freigabe** durch die Moderation. Bis dahin sehen ihn nur die Person, die gemeldet hat, und die Moderation. Ein geänderter Kommentar braucht wieder eine Freigabe.
- **Name:** Anzeigename nur mit Einwilligung (`ShowNamePublicly`, `cms.md`), sonst «Taucher:in». Ein gelöschtes Konto hat keinen Namen.
- **Ausgeblendet** (Moderation): öffentlich weg. Die Moderation kann das Ausblenden rückgängig machen.

### Auf der Platzseite

- Liste «Meldungen der letzten 14 Tage» im Block der Bedingungen: neueste zuerst, höchstens 5. Pro Meldung eine Zeile mit Datum, Sicht, Temperatur mit Tiefe, Name und dem Index der Prognose dieses Tages, der freigegebene Kommentar darunter, z.B. «21.10.2026 · Sicht 6.5 m · 12.4 °C auf 15 m · Taucher:in · Prognose: Index 6.1».
- Ohne Meldung fehlt die Liste (Entscheid Marc, 22.10.2026).
- Knopf «Tauchgang melden» klein im Kopf der Bedingungen beim Index (`ux.md`): eigene Seite (Static SSR, Antiforgery), mobil zuerst, wenige Felder, `noindex`.

### Moderation (`/admin/meldungen`)

- Kommentare, die auf Freigabe warten, älteste zuerst: Platz, Datum, Sicht, Kommentar, Name. «Freigeben» oder «Ablehnen» (Kommentar weg, die Zahlen bleiben).
- Jede Meldung lässt sich ausblenden und wieder einblenden. Endgültig löschen darf nur ein Admin, mit Rückfrage. Die Person, die gemeldet hat, darf ihre eigene löschen.
- Freigeben gilt nur für den Kommentar, den die Moderation gesehen hat. Wurde er inzwischen geändert, meldet die Seite das, und die Moderation prüft neu.
- Nur `Moderator` und `Admin`. Der Core prüft die Rechte selbst.

### Datenschutz

- «Meine Daten» zeigt die Zahl der eigenen Meldungen, der Export enthält sie.
- Wird ein Konto gelöscht, bleiben die Zahlen als anonyme Meldung ohne Autor, der Kommentar wird gelöscht. Sie bleiben als Daten für das Sichtmodell.
- Der Datenschutztext nennt Meldungen.
