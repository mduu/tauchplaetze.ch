# Story 014: Fakten und Ausblick pro Gewässer

**Status:** ✅ umgesetzt (13.12.2026)

## Ziel

Die Gewässerseite beantwortet zwei Fragen, bevor jemand einen Platz wählt: **Was ist das für ein Gewässer?** und **Wird es in den nächsten Tagen besser oder schlechter?** Seit dem 13.12.2026 zeigt sie die Plätze wie das Verzeichnis (`ux.md`, «Gewässerseite»). Diese Story ergänzt den Kopf der Seite mit zwei Kacheln.

## Teil 1: Steckbrief

Jede Zeile erscheint nur mit Wert: unbekannt heisst «fehlt», nie «nein».

| Angabe | Beispiel | Quelle |
|---|---|---|
| Maximale Tiefe | 136 m | Wikidata (`P4511`) |
| Fläche | 88.66 km² | Wikidata (`P2046`) |
| Seespiegel | 406 m ü. M. | `Elevation` |
| Stausee | Staumauer, gestaut 1971 | Wikidata (`P4792`, `P571`, nur bei Stausee `Q131681`) |
| Zuflüsse und Abfluss | Linth, Jona, Aabach, Wägitaler Aa und 4 weitere · Limmat | Wikidata (`P200`, `P201`), höchstens vier |
| Grund | Steilwände, Schlick | Redaktion |
| Bekannt für | ein bis drei Sätze | Redaktion, vier Sprachen |
| Mehr auf Wikipedia | Link in der Sprache der Seite, sonst Deutsch | Wikidata (Sitelinks) |

- **Wikidata (CC0):** einmal abgerufen am 13.12.2026, geprüft und in `water-bodies.json` übernommen (`facts`). Kein Job, kein Abruf im Betrieb: Tiefe, Zuflüsse und Staumauer ändern sich nicht. Der Seed überschreibt `WaterBodies.Facts` bei jedem Start. 74 von 83 Gewässern haben eine Wikidata-ID. Texte aus Wikipedia (CC BY-SA) übernehmen wir nicht, nur den Link.
- **Redaktion** (`/admin/gewaesser`): Grund (Steilwände, Hang, flacher Grund, Stein und Fels, Kies, Schlick, Pflanzen; mehrere möglich) und «bekannt für» in vier Sprachen, je höchstens 600 Zeichen. Moderation und Admin, ohne Revisionen.
- **Inhalt von Prod nach lokal** (ADR-011): Das Paket enthält Grund und «bekannt für». Der Import übernimmt sie nur für Gewässer, die lokal noch keine haben.
- **Inhalte:** Grund und «bekannt für» sind am Start leer. Die Moderation füllt sie, zuerst für die grossen Seen. Claude schreibt keine Texte über Gewässer ohne Prüfung.

## Teil 2: Ausblick

Kachel «Die nächsten Tage», links neben dem Steckbrief und aufgebaut wie die Prognose eines Platzes (Entscheid Marc, 13.12.2026): Tendenz als Satz, gross der Median des ersten Tags mit kleiner Verlaufslinie (Achse auf den Wertebereich zugeschnitten, mindestens 2 Punkte hoch), darunter die Tagesleiste mit Median, Balken und Tageswort. Das Tageswort ist der wichtigste Grund des Index (`ReasonCode`), den die meisten Plätze an diesem Tag haben, kurz wie auf der Platzseite («Wind», «trüb nach Regen»). Bei Gleichstand gilt die Reihenfolge der Gründe.

- **Wert pro Tag:** der Median des Tauch-Index aller freigegebenen Plätze des Gewässers, heute und die 4 folgenden Tage, nur Tage mit Index (`forecast.md`, «Verlauf»).
- **Tendenz:** Der letzte Tag mit Index liegt mindestens 0.5 über heute: «Eher besser». Mindestens 0.5 darunter: «Eher schlechter». Sonst «Etwa gleich». Mit weniger als zwei Tagen fehlt der Satz.
- **Später:** ein Satz zum Grund aus den Teilwerten («Wind lässt nach»).

## Entscheide (13.12.2026)

Entscheid Marc: Story umsetzen. Die offenen Punkte des Entwurfs gelten wie vorgeschlagen: Liste des Steckbriefs, Werte für den Grund, Schwelle 0.5, beide Teile zusammen. Abweichend vom Entwurf: kein wöchentlicher Job für Wikidata, sondern einmalige Übernahme in den Seed; keine Revisionen für Grund und «bekannt für».

## Technik

- `WaterBodies`: neue Spalten `Facts` (JSON), `Bottom` (Flags), `KnownForDe/En/Fr/It` (Migration `WaterBodyProfile`).
- Query `GetWaterBody` liefert den Steckbrief (`WaterBodyProfile`), Query `GetWaterBodyOutlook` den Ausblick, Command `UpdateWaterBodyProfile` speichert die Angaben der Redaktion.

## Specs

Nachgezogen: `datastructure.md`, `data-sources.md` (Wikidata), `forecast.md` («Verlauf»), `cms.md` (Gewässer), `ux.md` (Gewässerseite, Moderation).

## Kosten

Keine: kein Abruf im Betrieb, eine Query mehr pro Gewässerseite (im Output Cache).
