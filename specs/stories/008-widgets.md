# Story 008: Prognose-Widgets für andere Websites

**Status:** 📝 geplant.

## Ziel

Clubs, Tauchschulen und andere Websites zeigen die Tauchprognose eines Sees oder Platzes auf ihrer eigenen Seite. Ihre Leser sehen Index, Sicht und Sprungschicht ohne Umweg und kommen mit einem Klick auf tauchplaetze.ch.

Der Nutzen ist vor allem Sichtbarkeit und Besuche. Ein Backlink entsteht nur durch den normalen Link unter dem Widget (siehe «Einbinden»). Links im `iframe` zählen für die einbindende Seite nicht.

Vor der Umsetzung entstand eine Skizze mit fünf Varianten (A bis E) und Beispielwerten. Sie liegt als Artifact bei Marc. Die Beschreibung unten gilt.

## Varianten

Alle Varianten: dunkle Karte in den Farben der App (`--color-surface`, Rand `--color-border`, Radius 14 px), Schriften wie die Seite (Bricolage Grotesque für Namen und Index, IBM Plex Sans für Text, IBM Plex Mono für Labels in Grossbuchstaben). Der Index steht in der Farbe seiner Stufe (`--color-index-*`), die Sprungschicht in `--color-signal`. Unten links der Link «tauchplaetze.ch».

### See

- **A · Heute** (300 × 280): Label «Tauchprognose heute» mit Datum, Name des Sees, Index als grosse Zahl mit «von 10» und Einordnung. Darunter drei Werte: Sicht, Sprungschicht, Wind. Unten «{n} Plätze ansehen →». Die ganze Karte ist ein Link auf die Seite des Gewässers.
- **B · Nächste 5 Tage** (300 × 280): Name des Sees, fünf Balken mit Wochentag und Index in der Farbe der Stufe, darunter «Bester Tag: Samstag» mit Sicht. Unten «Details →».
- **C · Schmales Band** (728 × 90): dieselben Werte wie A in einer Zeile: See, Index, Sicht, Sprungschicht, Wind, «tauchplaetze.ch →».

### Platz

- **D · Platz mit Querschnitt** (300 × 440):
  - Kopf: Label «Tauchprognose heute», Name, Ort und See, rechts der Index.
  - Querschnitt wie `LakeCrossSection` der Seite, verkleinert: drei Schichten (`--color-lake-*`), Wellenlinie, Felswand mit Blasen, Sprungschicht als oranges Band mit Ober- und Unterkante und «11–14 m Sprungschicht», darunter «darunter oft klarer». Temperatur «an der Oberfläche» und «auf 20 m».
  - Sicht.
  - Mini-Prognose der nächsten 4 Tage nebeneinander: Kästchen mit Wochentag, Index in der Farbe der Stufe und kurzem Grund (`Reason_*_Short`: «windig», «ruhig», «trüb (Regen)», «viel Strömung»).
  - Unten «tauchplaetze.ch» und der Knopf «In 3D ansehen» (Pille mit Würfel) auf die 3D-Ansicht des Platzes (Story 007).
  - Bei der Umsetzung: Die Beschriftungen im Querschnitt sind klein (8 bis 9 px). Die Grafik höher machen oder die Hinweistexte weglassen.
- **E · Platz: heute und die nächsten Tage** (300 × 420), Favorit (Entscheid Marc, 03.12.2026):
  - Kopf: Label «Tauchprognose», Name, Ort und See.
  - Fläche «Heute» (`--color-surface-raised`): Index als grosse Zahl, daneben Wasser (Temperatur an der Oberfläche), Sicht, Sprungschicht von–bis («11–14 m»).
  - Die nächsten 4 Tage als Zeilen: Wochentag, Index in der Farbe der Stufe, kurzer Grund (`Reason_*_Short`), Wassertemperatur.
  - Unten «tauchplaetze.ch» und «In 3D ansehen».

Der Knopf «In 3D ansehen» erscheint nur bei Plätzen mit Gelände. Fehlt ein Wert (keine Sprungschicht, kein Index), gelten dieselben Texte wie auf der Platzseite, etwa «Sprungschicht nicht bestimmt».

## URLs und Parameter

- `/{lang}/widget/see/{slug}` und `/{lang}/widget/platz/{slug}`. Der Slug ist der Slug der Seite in dieser Sprache.
- Query-Parameter:
  - `ansicht`: `heute` (A, D), `tage` (B, E), `band` (C). Standard: `heute` beim See, `tage` beim Platz.
  - `3d`: `1` oder `0`, Knopf «In 3D ansehen» (nur Platz). Standard: `1`.
  - `hell`: `1` für ein helles Thema auf hellen Websites. Standard: `0`.
- Ein unbekannter Wert gilt als Standard, nie als Fehler. Ein unbekannter Slug ergibt ein leeres Widget mit Link auf tauchplaetze.ch, keinen Fehler auf der fremden Seite.

## Einbinden

Auf der Seite des Platzes bzw. Gewässers ein kleiner Abschnitt «Auf deiner Website einbinden» mit Vorschau und Code zum Kopieren:

```html
<iframe src="https://tauchplaetze.ch/de/widget/platz/baumgaertli-kuessnacht-sz?ansicht=tage" width="300" height="420" title="Tauchprognose Baumgärtli" loading="lazy" style="border:0"></iframe>
<a href="https://tauchplaetze.ch/de/tauchplaetze/baumgaertli-kuessnacht-sz">tauchplaetze.ch</a>
```

- Der Link unter dem `iframe` trägt den Namen der Seite, keinen Suchbegriff wie «Tauchplätze Schweiz». Google wertet Links in verbreiteten Widgets mit Suchbegriffen als Linkschema.
- Links im Widget öffnen in einem neuen Tab (`target="_blank"`, `rel="noopener"`).

## Technik

- Statische Seite (Static SSR) ohne Layout der App, ohne JavaScript, ohne Cookie, ohne Tracking. Die Werte kommen aus denselben Queries wie die Platz- und Gewässerseite.
- Output Cache wie die öffentlichen Seiten, Tag `AllPages`, damit Commands und der Prognose-Job das Widget leeren.
- `noindex`, kein `hreflang`, kein Eintrag in der Sitemap. In `robots.txt` nicht sperren, sonst sieht Google den `noindex` nicht.
- Die Sicherheits-Header erlauben das Einbetten nur für `/{lang}/widget/…` (`frame-ancestors *`). Alle anderen Seiten bleiben nicht einbettbar.
- Alle Texte aus den bestehenden Ressourcen (`ForecastStrings`, `SharedStrings`) in vier Sprachen. Neue Texte (etwa «Plätze ansehen», «In 3D ansehen», «Bester Tag») in alle vier `.resx`.
- Kosten: Jeder Aufruf einer fremden Seite ist ein Aufruf bei uns, meist aus dem Output Cache. Bei starker Nutzung die Last im Echolot beobachten.

## Neuigkeit

Mit der Umsetzung ein Eintrag im Echolot in vier Sprachen, etwa «Prognose für deine Website».
