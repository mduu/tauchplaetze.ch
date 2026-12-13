# Story 015: Erstbewertung aus Seegrund und Gewässer

**Status:** ✅ umgesetzt und abgeschlossen (13.12.2026). Die Moderation hat die Vorschläge übernommen; Seite und Code sind danach wieder entfernt (Entscheid Marc). Der Code liegt in Commit `e59c7f9`.

## Ziel

Möglichst viele Plätze haben mindestens eine Schwierigkeit. Am 13.12.2026 hatten lokal 321 von 367 öffentlichen Plätzen keine. Ein Platz ohne Bewertung fällt bei jedem Filter weg (Story 006).

## Entscheid Marc (13.12.2026)

Eine einmalige Aktion mit Prüfung davor, Vorschläge standardmässig übernehmen. Keine Daten anderer Websites: Wir schätzen aus eigenen Daten (Weg 2). Die maximale Tiefe fehlt bei fast allen Plätzen und taugt darum nicht als Eingabe. Grundlage ist das Höhenraster der 3D-Ansicht (Story 007), in Prod für rund 243 Plätze.

## Umsetzung

- **Regeln:** `dive-site.md`, «Erstbewertung». Schwierigkeit, Steilwand und Strömung vorausgewählt; Wrack und Höhle aus einem Wort im Text, nicht vorausgewählt. Umgebung und UW-Leben schätzt die Regel nicht.
- **Wissen von Claude** (Entscheid Marc, 13.12.2026): Werte für 16 bekannte Plätze mit Begründung, nur wo Claude sicher ist, in `Seed/rating-knowledge.json`. Sie ersetzen den Vorschlag der Regel, sind vorausgewählt (ausser dem als unsicher markierten Eintrag) und gehen wie alle Vorschläge erst nach der Prüfung online. Keine Werte für die übrigen Plätze: Dort könnte Claude nur raten.
- **Seite** `/admin/erstbewertung` (`cms.md`): Vorschläge mit Grund, Häkchen pro Wert, «Ausgewählte übernehmen». Pro Platz eine freigegebene Version mit Notiz, nur leere Felder. Bleibt nach der Aktion für neue Plätze nützlich.
- **Technik:** Query `GetRatingSuggestions` (liest Raster aus Blob Storage, `TerrainShape`), Regeln in `RatingEstimate`, Command `ApplyRatingSuggestions`.

## Erwartung

Flüsse (46) und Seen mit Raster bekommen Schwierigkeit und Strömung, Seen mit Raster auch eine Steilwand. Seen ohne Raster bekommen nur die Strömung, Seen ab 1000 m ü. M. zusätzlich die Schwierigkeit. Die übrigen Plätze bleiben für die Redaktion.

## Kosten

Keine: kein neuer Abruf, die Raster liegen schon in Blob Storage. Der erste Aufruf der Seite nach einem Start liest rund 200 Raster zu 314 KB, danach kommt die Form aus dem Speicher.

## Neuigkeit

Keine eigene: Die Bewertungen sind Inhalt der Plätze.
