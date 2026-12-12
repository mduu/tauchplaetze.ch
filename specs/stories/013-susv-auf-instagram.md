# Story 013: Meldungen des SUSV auf Instagram

**Status:** ✅ umgesetzt (12.12.2026)

## Ziel

Gibt die Moderation einen Eintrag des SUSV frei, erscheint er gleich danach als Feed-Post auf Instagram. So erfahren Taucher von Sperrungen und neuen Projekten, ohne die Platzseite zu öffnen. Baut auf Story 002 (Bestätigung), Story 009 (Konto, Reservierung) und Story 010 (Feed-Posts) auf.

## Inhalte (Entscheid Marc, 12.12.2026)

- **Alle Themen:** Einschränkungen (Info, Warnung, Sperrung) und Projekte (Defibrillator, mobile Toilette, Förderprojekt, Inklusions-Tauchplatz).
- **Gleich nach der Freigabe:** Das Bestätigen auf `/admin/susv` startet den Job `Instagram` im Hintergrund, nur für den SUSV. Mehrere Posts am selben Tag sind möglich. Jeder Lauf des Jobs (07:00, 13:30, 19:00, «Jetzt posten») holt nach, was dabei scheiterte.
- **Nur neue Freigaben:** Es zählt die erste Bestätigung (`FirstConfirmedAt`) ab dem 12.12.2026, nicht älter als 60 Tage. Spätere Prüfungen («gesehen», Änderung von Plätzen oder Zeitraum) lösen keinen zweiten Post aus.
- **Nur Sichtbares:** wie auf der Platzseite. Eine Einschränkung nur, solange ihr Zeitraum nicht vorbei ist. Ignorierte oder bei der Quelle entfernte Einträge nie. Mindestens ein veröffentlichter Platz.
- **Höchstens fünf pro Lauf:** Die übrigen folgen im nächsten Lauf. Schutz gegen eine Flut, wenn die Moderation viele Einträge auf einmal freigibt.
- **Zusage:** Der SUSV wünscht, dass seine Massnahmen sichtbar sind (Story 002). Logo und Quelle stehen auf jedem Post (Entscheid Marc, 12.12.2026: direkt einschalten).

## Als Meldung des SUSV erkennbar

- **Bild** (1080 × 1350, Farben und Schriften wie Story 009): oben rechts das Logo des SUSV mit Namen, unverändert auf heller Fläche. Links die Plakette (Art der Einschränkung in der Signalfarbe bei Sperrung und Warnung, sonst das Thema in der Akzentfarbe). Darunter «Meldung des SUSV · {Datum der Freigabe}», der Titel und bei einer Einschränkung der Zeitraum und der Text (höchstens 500 Zeichen, gekürzt am Satzende, wie im Banner). Bei einem Projekt der feste Satz der Platzseite (Story 004). Unten die Plätze mit See (höchstens drei, dann «und n weitere»), die Quelle «Schweizer Unterwasser-Sport-Verband SUSV · susv.ch» und «Zum Platz · Link im Profil».
- **Bildtext:** beginnt mit «Meldung des SUSV:», dann Titel und Zeitraum, Text (höchstens 1500 Zeichen), Plätze, Quelle mit susv.ch und wenige Hashtags.
- Texte aus `ForecastStrings` (`Social_Susv*`) und `DiveSiteStrings` (`Notice_*`, `Susv_*`) in vier Sprachen. Gepostet wird Deutsch.

## Technik

- Der Command `PublishInstagram` postet in jedem Lauf zuerst Story, Ausblick oder Echolot nach Termin, dann die fälligen Einträge des SUSV. Mit `OnlySusv` nur den SUSV.
- **Nie doppelt:** Art `Susv` in `SocialPosts`, Gegenstand `susv:{id}` (unique). Der Unique Index auf Tag und Art gilt für `Susv` nicht. Reserviert ein gleichzeitiger Lauf denselben Eintrag, lässt der zweite ihn aus. Sonst wie Story 009: Scheitert die Vorbereitung, holt der nächste Lauf den Post nach. Scheitert das Veröffentlichen, kein zweiter Versuch.
- **Bilder:** `{datum}-susv-susv-{id}.jpg` im Container `social`, nach 14 Tagen gelöscht.
- **Logo:** `assets/partner/susv/susv-logo-mit-namen.jpg`, im Core eingebettet.
- **Kosten:** ein Post pro Freigabe, rund drei Calls bei Instagram. Praktisch keine.

## Specs

Nachgezogen: `specs/datastructure.md` (`FirstConfirmedAt`, `SocialPosts`), `specs/infrastructure.md` (Job, Bilder), `specs/cms.md` (Job).

## Neuigkeit

Keine: Die Website ändert sich nicht. Die Posts erscheinen nur auf Instagram.
