# UX

Die Oberfläche beantwortet zuerst die Frage «Wo soll ich tauchen gehen?». Danach liefert sie alles, was man für den Tauchgang braucht. Das Erscheinungsbild ist dunkel («Kaltwasser-Nacht»), siehe `design-system.md`. Die Mockups liegen in `design/`.

## Grundsätze

- **Antwort zuerst.** Die Startseite zeigt sofort die beste Wahl und die Rangliste. Keine Einleitung, kein Marketingtext davor.
- **Mobile first.** Viele schauen am Morgen auf dem Handy oder am Parkplatz.
- **Ehrlich.** Prognose als Indikator kennzeichnen. Datenalter zeigen. Quellen nennen.
- **Bilder tragen.** Unterwasserfotos sind das stärkste Element. Platzhalter nur, solange keine Fotos da sind.
- **Sicherheit sichtbar.** Notfallnummern und Hinweise (Schiffsverkehr, Verbote) auf jeder Platzseite.
- **Keine Konten für Besucher.** Favoriten und Standort bleiben im Browser. Ein Konto braucht nur, wer beiträgt.
- **Ein Klick auf einen Punkt der Karte öffnet seine Seite.** Das gilt für Tauchplätze, Füllstationen und Gewässer auf jeder Karte, ohne Zwischenschritt über die Beschriftung (Entscheid Marc, 23.12.2026).

## Informationsarchitektur

```
/{lang}                         Start = Prognose «Wo tauchen wir heute?»
/{lang}/prognose                301 auf die Startseite (übersetzt, siehe `i18n.md`)
/{lang}/tauchplaetze            Verzeichnis (Liste + Karte, Filter)
/{lang}/tauchplaetze/{slug}     Tauchplatzseite
/{lang}/tauchplaetze/{slug}/versionen   Versionen des Platzes (noindex)
/{lang}/tauchplaetze/{slug}/bearbeiten  Bearbeiten-Modus (angemeldet, noindex)
/{lang}/tauchplaetze/neu        Neuen Platz vorschlagen (angemeldet, noindex)
/{lang}/gewaesser               Gewässer-Übersicht (Seen und Flüsse)
/{lang}/gewaesser/{slug}        Gewässerseite
/{lang}/ueber                   Über, Datenquellen, Impressum, Datenschutz
/{lang}/echolot                 Echolot: Datenstand und Neuigkeiten
/{lang}/partner                 Partner (zuerst der SUSV)
/{lang}/schifffahrt             Tauchen und Schifffahrt (Regeln der BSV)
/{lang}/site/{slug}             kurzer Link auf einen Platz (Mails, CMS), 301 auf den Pfad der Sprache
/{lang}/account/…               Konto: Profil, Meine Vorschläge, Meine Daten, Konto löschen (noindex)
/admin/…                        Admin-Bereich: Moderation (Moderatoren und Admins, ohne Sprachpräfix)
/admin/plattform/…              Plattform: Konten, Prognose, Jobs, Mail-Queue, Inhalt, Analyse (nur Admins)
```

Pfadsegmente pro Sprache: siehe `i18n.md`.

Hauptnavigation: Prognose · Tauchplätze · Gewässer (Buddy-Gruppen folgen mit Phase 1). Rechts: **Info-Menü** (Knopf «i», Entscheid Marc, 21.11.2026) mit zwei Einträgen mit Symbol und Untertitel: «Über tauchplaetze.ch» und «Echolot» mit der Zeile zum Gesamtzustand der Daten (aktuell grün, teilweise verspätet orange, gestört rot; der schlechteste Zustand der Quellen mit Daten, `GetDataHealth`, im Web 5 Minuten im Speicher; zusammen mit dem Output Cache der Seite kann er bis rund 65 Minuten alt sein, bewusst in Kauf genommen). Danach Konto (angemeldet als Aufklappmenü mit Profil, Meine Vorschläge, für Moderatoren «Moderation», für Admins «Plattform» und Abmelden, sonst «Anmelden») und Sprachwahl als Aufklappmenü (Knopf mit dem Kürzel der aktuellen Sprache, darunter Kürzel und Name jeder Sprache). Das Menü ist ein `<details>` und geht ohne JavaScript; mit JavaScript schliesst es bei Klick daneben und mit Escape. Bis 1000 px Breite stehen Logo, Konto und Sprache in der ersten Zeile und die Navigation darunter (auf dem Handy seitlich scrollbar). Bis 720 px ersetzt ein Menü-Knopf (☰) Info-Menü, Konto und Sprache. Er öffnet ein Menü über die ganze Breite mit den Gruppen Info (Über, Echolot mit Gesamtzustand), Konto (Anmelden bzw. die Einträge des Kontomenüs) und Sprache (vier Knöpfe DE · EN · FR · IT, die aktuelle gefüllt). Die Hauptnavigation bleibt sichtbar.

## Seiten

### Startseite «Wo tauchen wir heute?»

Mockup: `design/start.dc.html`.

1. Kopf: Logo, Navigation, Sprachwahl.
2. Titel als Frage, abhängig vom gewählten Tag («… heute?», «… am Sonntag?»).
3. Kurzer Satz, woher die Prognose kommt, mit Link «So entsteht die Prognose» auf die Seite «Über» (`#prognose`).
4. Tagesauswahl als Pillen (heute plus 4 Tage). Tage ohne Index tragen den Zusatz «Ausblick». Umkreis-Auswahl («25 km ab Zürich · Ort wählen»), mit gewähltem Ort darunter die Pillen 15, 25 und 40 km (Standard 25 km; 60 km war für die Schweiz kein Umkreis mehr, Marc 19.10.2026). Ohne gewählten Ort: «ganze Schweiz · Ort wählen».
5. **Beste Wahl** (grosse Karte über die ganze Breite; breit links der Text, rechts der Querschnitt, schmal der Querschnitt oben):
   - Label «Beste Wahl für heute» bzw. «… für Dienstag», darunter der Satz «Der Platz mit dem höchsten Index in der Schweiz» bzw. «… im Umkreis». So ist klar, dass die Karte die Nummer 1 der Rangliste zeigt.
   - Seequerschnitt als Illustration mit Oberflächentemperatur, Temperatur auf 20 m und Sprungschicht.
   - Name, Ort, See, Tauch-Index gross.
   - Kacheln: Oberfläche, auf 20 m, Sprungschicht, Wind.
   - Begründung in einem Satz.
   - Aktionen: «Zum Tauchplatz». «Buddy für {See} finden» folgt mit den Buddy-Gruppen (Phase 1).
6. **Rangliste im Umkreis** (unter der Beste Wahl, über die ganze Breite, breit in zwei Spalten): Rang, Name (Link), Ort · See, Balken, Index, Begründung. Die ersten 10 Plätze offen, der Rest hinter «Alle {n} Plätze anzeigen».
   - Solange weniger als 80 % der Plätze einen Index haben, steht über der Liste «Prognose bisher für Rhein, Zugersee und Zürichsee. Weitere Gewässer folgen.» Die Gewässer liefert der Core (`GetBestSites`), der Hinweis wächst und verschwindet mit dem Ausbau.
   - **Streuung** (Entscheid Marc, 20.10.2026): höchstens 2 Plätze pro Gewässer. Die weiteren stehen beim zweiten Platz aufklappbar als «+ {n} weitere am {Gewässer}» (`<details>`, ohne Rang). So zeigt die Rangliste mehr verschiedene Gewässer.
   - **Mit gewähltem Ort** zählt in der Reihung auch die Distanz (`forecast.md`, «Rangliste»). Der angezeigte Index bleibt, dazu steht die Distanz («25 km»).
   - **Bergsee:** Seen ab 700 m ü. M. tragen die Notiz «Bergsee · 1796 m ü. M.» in Rangliste, Beste Wahl und im Hero der Platzseite. Die Schweizer Tauchtabellen (Bühlmann) haben ab 700 m eine eigene Höhenstufe. Keine Abwertung im Index.
   - **Bergseen ab 1500 m** (Entscheid Marc, 22.10.2026): nicht in Beste Wahl und Rangliste. Sie stehen unter der Rangliste aufklappbar als «Bergseen ab 1500 m ({n})» mit dem Satz «Meist ein geplanter Ausflug, darum nicht in der Rangliste.», ohne Rang.
   - **Ort merken:** Ein gewählter Ort und der Umkreis bleiben in einem funktionalen Cookie `tp_area` (ein Jahr, `SameSite=Lax`, nur Schlüssel des Orts und km, z.B. `zuerich:25`). Die Startseite ohne `ort` nutzt das Cookie. Ein Link mit `ort` hat Vorrang und ersetzt die Wahl. «Ganze Schweiz» (`?ort=schweiz`) löscht sie. «Meinen Standort verwenden» erscheint nur mit JavaScript und fragt den Standort erst auf Klick ab. Der Browser rundet auf den nächsten Ort der Liste, gesendet wird nur dessen Schlüssel, nie eine Koordinate.
   - Mit gewähltem Ort folgen unter der Rangliste die Plätze im Umkreis ohne Index, gedämpft und ohne Rang («noch keine Prognose»), nächster zuerst, höchstens 10, dazu «und {n} weitere Plätze ohne Prognose».
7. Hinweis: «Der Index ist ein Indikator …».
8. Seen im Überblick (geplant): Kachel pro See mit Temperatur, Mini-Verlauf der Klarheit und Trendtext.
8. Buddy-Block (geplant, Phase 1): Links zu den WhatsApp-Gruppen.
10. Fuss: Datenquellen, Hinweis «Tauche nie allein», Notfallnummern, Links «Über · Echolot · Partner · Impressum · Datenschutz», daneben das Symbol von Instagram mit «Instagram» als Link auf das Konto von tauchplaetze.ch (neuer Tab, `rel="me"`, Story 009).

Die vier Schritte «Keine Meldungen nötig. Der See verrät es selbst.» stehen seit dem 18.10.2026 auf der Seite «Über» (Entscheid Marc): Die Startseite gibt zuerst die Antwort, die Erklärung ist für Neue.

Tagesauswahl und Umkreis ändern die URL (`?tag=2026-10-20`, `?ort=zuerich`, `&km=15`; ohne `km` gilt 25, ein anderer Wert als 15, 25 oder 40 ebenfalls). Alte Links ohne `km` funktionieren weiter. Die Seite bleibt Static SSR.

### Über

Pfad `/de/ueber`, `/en/about`, `/fr/a-propos`, `/it/chi-siamo`. Nicht in der Hauptnavigation, sondern im Fuss («Über · Echolot · Partner · Impressum · Datenschutz») und als Link von der Startseite. Abschnitte mit Ankern:

1. **So entsteht die Prognose** (`#prognose`): die vier Schritte (Seemodell, Satellit, Wetter und Zuflüsse, Community als Bonus), dann «Was in den Index einfliesst» (Entscheid Marc, 20.10.2026: nachlesbar, wie ganzheitlich gerechnet wird): eine Tabelle mit den vier Teilwerten, Gewicht und Quellen, darunter kurze Abschnitte zu Klarheit (Sentinel-2 in Ufernähe, Sentinel-3 mit Uferfaktor, Alter, Algen, Regen und Zuflüsse seit dem Bild), «Die Sicht begrenzt den Index», Wind im Tauchfenster, Zuflüsse und Regen (Median, Vorhersage BAFU, Distanz zur Mündung), Schichtung, Fluss (Station, Strömungsabzug), Strömung im See (nur Information), wann gerechnet wird und was bei fehlenden Daten passiert, dazu die Version der Regel. Alle Zahlen kommen aus der Query `GetForecastRules` (dieselben Werte wie der Lauf), nicht aus den Texten. Danach die Datenstufen 3 bis 1 kurz erklärt und der Hinweis «Der Index ist ein Indikator».
2. **Datenquellen** (`#quellen`): Eawag Alplakes, MeteoSchweiz über Open-Meteo, BAFU Hydrodaten über existenz.ch und die Abflussvorhersage direkt vom BAFU, swisstopo (Landeskarte, Luftbild, swissBATHY3D), OpenStreetMap (ODbL), je mit Link und Lizenz (`data-sources.md`). Dazu der SUSV für Tauchverbote, Einschränkungen und Projekte an den Plätzen, mit Link auf susv.ch und auf die Seite «Partner». Dazu das BAV für die Schiffstationen der Ebene «Schifffahrt» (Quellenangabe «öV-Haltestellen Bundesamt für Verkehr BAV»). Solange die Seite «Partner» ausgeblendet ist, verlinkt der Eintrag des SUSV nur auf susv.ch.
3. **Impressum** (`#impressum`): Betreiber (Name, Adresse) aus `Operator:*` (`infrastructure.md`), Kontakt über das Formular, Haftungshinweis. Fehlen Name oder Adresse: «Angaben folgen».
4. **Kontakt** (`#kontakt`): Formular mit Name (optional), E-Mail für die Antwort (Pflicht), Bezug (optional) und Nachricht (10–4000 Zeichen). Der Command `SendContactMessage` schickt sie per Mail an `Operator:Email`, Antwort an die Absenderin (Reply-To), Betreff «tauchplaetze.ch Kontakt: …». Die Nachricht wird nicht gespeichert. Eine Nachricht mit gesperrter Domain (`Contact:BlockedDomains`, `infrastructure.md`) wird still verworfen. Unter der Nachricht steht «Mindestens 10 Zeichen.»; ist ein Feld ungültig, werden Rahmen und Hinweis rot. Nach dem Klick auf «Senden» ist der Knopf gesperrt und zeigt einen Spinner (`data-busy-on-submit`, `site.js`). Nach dem Senden Redirect mit «Danke!» (`?kontakt=gesendet`). Plätze der Stufe 0 verlinken mit «Schreib uns.» auf das Formular, Bezug vorausgefüllt (`?bezug={Name}`).
   - **Schutz:** Honeypot (Feld «Website», per CSS ausserhalb des Bildschirms, `aria-hidden`, `tabindex=-1`), Zeitfalle (Timestamp mit Data Protection signiert, unter 3 s oder über 6 h ungültig), Rate Limit 5 POST pro Stunde und Client (nur im Arbeitsspeicher, `infrastructure.md`). Nach einem Fehler bleibt der gesendete Timestamp gültig, damit ein zweiter Versuch nicht als «zu schnell» gilt. Honeypot oder zu schnell: Die Seite meldet «gesendet», sendet aber nichts.
5. **Datenschutz** (`#datenschutz`): Besuch, Speicherort (mit dem Satz «Mails versenden wir über einen Schweizer E-Mail-Anbieter», ohne Namen, Entscheid Marc 20.10.2026), Konto, Beiträge und Fotos, Kontaktformular, Standort und Karten, Routen, Rechte («Meine Daten», «Konto löschen»), Verweis auf das Formular.

Die E-Mail-Adresse des Betreibers erscheint nirgends auf der Website, auch nicht verschleiert (Entscheid Marc, 18.10.2026).

`canonical` der Seite ist immer `/{lang}/{segment}` ohne Parameter (`?bezug`, `?kontakt`). Die Seite ist vom Output Cache ausgenommen: Das Formular trägt ein Antiforgery-Token und einen Timestamp pro Aufruf.

### Echolot

Pfad `/de/echolot`, `/en/sonar`, `/fr/sondeur`, `/it/ecoscandaglio` (Entscheid Marc, 21.11.2026). Titel «Echolot» mit Untertitel «Datenstand und Neuigkeiten» (EN «Sonar – Data status and news», FR «Sondeur – État des données et nouveautés», IT «Ecoscandaglio – Stato dei dati e novità»). Für alle verständlich, auch für Leute, die nicht tauchen. Indexiert und in der Sitemap. Im Fuss neben «Über», dazu verlinkt aus «Über» (Navigation und Abschnitt Datenquellen). Static SSR im Output Cache; die Jobs für Abfluss und Pegel nehmen die Seite mit ihren Tags aus dem Cache.

1. **Kopf:** Eyebrow «Unter der Oberfläche», Titel, Untertitel, Lead. Darunter ein Satz zur Lage mit Rand links in der Farbe des schlechtesten Zustands: «Alle Daten sind aktuell.» oder «Gestört: Wetter. Verspätet: Satellit.», dazu «Stand 21.11.2026 · 09:14». Daneben die **Echolot-Anzeige** (`EcholotSounder`, SVG) im Stil des Seequerschnitts: Wasseroberfläche als Wellenlinie, darunter warme Schicht, Sprungschicht als oranges Band mit Ober- und Unterkante («15 m», «23 m») und kaltes Tiefenwasser, Raster 10/20/30 m, Temperatur an der Oberfläche und in 30 m, Seegrund, Fische, ein langsamer Lichtstreifen (aus bei `prefers-reduced-motion`). Die Anzeige ist ein **Beispiel**, nicht die beste Wahl (Entscheid Marc, 21.11.2026: die beste Wahl gehört auf die Startseite): der neueste Prognosetag bis heute mit Sprungschicht an einem veröffentlichten Platz, bei mehreren zuerst höhere Datenstufe, dann dickere Sprungschicht. Im Winter ist das oft ein Tag aus dem Herbst. Im Kleingedruckten «Sprungschicht 15–23 m» und «Beispiel: Lago di Lugano-Acquedetto, Luganersee · Prognose vom 21.11.2026» mit Link auf den Platz. Ohne solchen Tag nur Wasser und Grund mit «Noch keine Prognose mit Sprungschicht».
2. **Datenstand** («Wie frisch sind die Daten?»): eine Kachel pro Quelle (`GetEcholot`): Tauch-Index, Seemodelle, Wetter, Satellit, Abfluss der Flüsse, Seepegel, Hinweise des SUSV (Herkunft «SUSV», Satz «heute um 04:30 abgeglichen», Zahl der Einträge an Plätzen). Pro Kachel Herkunft (Mono), Zustand mit Punkt, Name, ein Satz mit Zeit («heute um 06:32», «gestern um 13:00», «am 18.11. um 13:00») und Zahl der Plätze oder Stationen; beim Satellit das Datum des neuesten Bilds. Zustände: aktuell (`--color-status-ok`), verspätet (`--color-signal`), gestört (`--color-notice-closure`), keine Daten. Das Wort steht immer neben der Farbe. Darunter Legende und Link «Wie funktioniert tauchplaetze.ch? So entsteht die Prognose →» auf «Über» (`#prognose`).
   - Regeln (`EcholotRules`): Tauch-Index nach dem letzten brauchbaren Lauf, verspätet ab 18 h, gestört ab 30 h. Seemodelle, Wetter und Satellit nach den Calls dieses Laufs: mehr als 10 % gescheitert verspätet, alle gescheitert gestört, nie besser als der Lauf (Entscheid Marc, 21.11.2026: einzelne Fehler pro Lauf sind normal, etwa ein Timeout oder ein Punkt ohne Wert; vorher galt schon ein Fehler als verspätet, und die Seemodelle standen fast immer auf Orange). Satellit zusätzlich verspätet, wenn das neueste Bild älter als 5 Tage ist (meist Wolken). Abfluss verspätet ab 2 h, Seepegel ab 3 h, beide gestört ab 24 h. Hinweise des SUSV nach dem letzten erfolgreichen Lauf des Imports: verspätet ab 36 h, gestört ab 72 h. Keine Fehlertexte, keine technischen Details.
3. **Neuigkeiten** («Die letzten Neuigkeiten»): Einträge an einer gestrichelten Lotleine, neueste zuerst. Neue Funktionen aus `src/Tauchplaetze.Core/Features/Echolot/news.json` (Titel und Text in vier Sprachen, gepflegt mit jedem Commit, AGENTS.md) als Karte; erstmals beschriebene Plätze (`cms.md`, «Erste Beschreibung») pro Tag als ein Eintrag mit Links als Pillen («Neu beschrieben · 3 Plätze»); neue oder erstmals beschriebene Füllstationen ebenso («Neues bei 2 Füllstationen», Story 016). Höchstens 20 Einträge; gibt es ältere, steht am Ende «Hier stehen die letzten 20 Neuigkeiten. Ältere sind nicht mehr aufgeführt.» Bis 560 px steht das Datum über der Karte.

### Partner

Pfad `/de/partner`, `/en/partners`, `/fr/partenaires`, `/it/partner` (Entscheid Marc, 24.11.2026). Im Fuss zwischen «Echolot» und «Impressum». Indexiert und in der Sitemap. Static SSR im Output Cache. Alle Texte aus den Ressourcen.

1. **Kopf:** Titel «Partner», Lead: Wer das Tauchen in der Schweiz möglich macht. Darunter klein: «Kein Partner bezahlt für seinen Eintrag.»
2. **Ein Eintrag pro Partner**, als Karte: Logo, Name, kurzer Text, Links. Reihenfolge fest im Code. Einträge sind nie bezahlt (`vision.md`, «Finanzierung»).
3. **SUSV (erster Eintrag):** Logo, «Schweizer Unterwasser-Sport-Verband». Text: Der SUSV handelt Lösungen mit Behörden aus, verbessert Einstiege, stellt Toiletten und Defibrillatoren auf. An den meisten Plätzen ist das Tauchen nur geduldet. Wer Mitglied wird, hilft, dass es so bleibt. Links: «Mitglied werden» (Einzelmitglied) und «Tauchplatzförderung des SUSV», beide auf susv.ch in der Sprache der Seite. Französisch und Italienisch heisst der Verband «FSSS». susv.ch hat keine englischen Seiten: Englisch verlinkt die deutsche Fassung, der Link trägt den Zusatz «(in German)». Darunter eine Zeile mit Zahlen aus der Datenbank: «An {n} Plätzen zeigen wir Hinweise und Projekte des SUSV.» mit Link ins Verzeichnis. Ohne bestätigte Einträge fehlt die Zeile. Sie kommt mit den bestätigten Einträgen (Stories 002 bis 004); bis dahin liest die Seite keine Daten.

Den Wortlaut zum SUSV stimmt Marc mit dem SUSV ab. Der Text auf der Seite ist ein Entwurf (Story 001).

### Tauchen und Schifffahrt

Pfad `/de/schifffahrt`, `/en/shipping`, `/fr/navigation`, `/it/navigazione` (Entscheid Marc, 27.11.2026). Eine eigene Seite, weil sie eine Regel erklärt und nicht das Projekt. Die Seite «Über» bleibt für Prognose, Quellen und Impressum. Indexiert und in der Sitemap. Static SSR im Output Cache. Alle Texte aus den Ressourcen. Verlinkt von der Zeile unter der Platzkarte, vom Eintrag des SUSV auf «Partner» und von «Über». Nicht im Fuss.

1. **Kopf:** Titel, Lead: An vielen Plätzen ist das Tauchen nur geduldet. Wer die Regeln kennt, hilft, dass es so bleibt.
2. **Wo Sporttauchen verboten ist:** die fünf Fälle aus Art. 77 Abs. 3 BSV, je ein Satz, mit dem Zeichen der Ebene «Schifffahrt» daneben (Kreis, Linie, Fläche).
3. **So verhältst du dich:** Flagge «A» setzen (Art. 32), Schiffe halten 50 m Abstand zur Flagge (Art. 49), Einstieg und Route abseits von Hafen und Landungsstelle wählen.
4. **Was die Karte zeigt und was nicht:** belegte Daten, 100 m um Landungsstellen, 50 m um die Mitte von Häfen und Bojenfeldern, «Orientierung, nicht rechtsverbindlich».
5. **Der SUSV:** Er spricht mit Seepolizei und Schifffahrtsgesellschaften. Link auf «Partner».
6. **Quelle:** Link auf die BSV bei Fedlex mit dem Stand der gelesenen Fassung.

Der Wortlaut bleibt, wie er ist. Wer eine Änderung will, schlägt sie vor (Entscheid Marc, 04.12.2026).

### Tauchplatzseite

Mockup: `design/tauchplatz.dc.html`.

1. Hero: Titelbild (`HeroMediaId`, mit «Titelbild: {Fotograf}» oben rechts und Verlauf nach unten für die Lesbarkeit) oder die Unterwasser-Illustration. Mit Prognose zeigt die Illustration die Sprungschicht von heute als Band mit Ober- und Unterkante in Metern (0 bis 40 m auf den oberen 60 % der Höhe). Ohne Sprungschicht zeigt sie keine Linie, ohne Prognose die Linie aus dem Entwurf. Brotkrumen «See › Gemeinde», der See als Link auf seine Gewässerseite, Name gross, darunter «auch bekannt als …» (falls vorhanden), die Symbolleiste gross mit Text (`SiteSymbolBar`, Story 006): Sperrung oder Warnung heute, Schwierigkeit, maximale Tiefe, Defibrillator, Toilette, Parkplatz, Flaggenhalter, Inklusion, Ausbildung, Steilwand, Wrack, Fluss, Bergsee mit Höhe. Sie ersetzt die Zeile «Bergsee» und das Tag «Inklusion».
2. **Hinweise** (falls heute gültig; was in den nächsten 14 Tagen beginnt, als schmale Zeile ohne Banner, alles Spätere klein in «Lage und Einstiege», `dive-site.md`, «Anzeige nach Zeitraum»): Banner direkt unter dem Hero, schwerster zuerst. Farbe nach Art, Art und Enddatum als Label («Gesperrt · bis 01.04.2027»), darunter der Text. Siehe `dive-site.md`, «Hinweise». Eine gültige Einschränkung des SUSV steht im selben Banner, nach Schwere eingereiht: Label mit Art und Zeitraum, rechts das Logo des SUSV, darunter Titel, Text (höchstens 500 Zeichen) und der Link «Mehr beim SUSV» auf die Seite des Eintrags bei susv.ch (`stories/003-susv-einschraenkungen-im-banner.md`). An Seeplätzen danach, nur ausserhalb des üblichen Bereichs und ab 30 cm Abstand zum üblichen Stand, der Hinweis zum Seepegel. Er hebt sich von den Hinweisen der Moderation ab (Entscheid Marc, 21.11.2026): kein Balken links, nur ein feiner Rahmen in der Farbe einer Warnung, links ein rundes Symbol (Pegellatte mit Wasserlinie, Pfeil nach unten oder oben) und neben dem Label das Etikett «Messwert BAFU». Label «Seepegel sehr tief» oder «Seepegel sehr hoch», Text «Der See steht auf 405.55 m ü. M., 37 cm unter dem üblichen Stand für diese Jahreszeit. Ein- und Ausstiege können schwieriger sein als beschrieben.», darunter klein «Daten: BAFU · Station Zürichsee – Zürich · gemessen 08:00» (`forecast.md`, «Seepegel»).
3. **Tauchbedingungen:** Satz («Heute ein guter Tag.») und Index gross.
   - Temperaturprofil als Diagramm (Temperatur über Tiefe) mit markierter Sprungschicht.
   - Kacheln: Sicht-Indikator (Stufe für die Ufernähe; mit Sentinel-2 «Satellit (Sentinel-2) vom 15.10.: ca. 5.4 m in Ufernähe», mit Sentinel-3 «Satellit vom 05.10.: ca. 6.3 m in der Seemitte, in Ufernähe ca. 4.4 m»; dazu «besser ab 18 m»), Wind, Algen, bei Seen mit 3D-Modell Strömung («ruhig» mit Pfeil in Fliessrichtung, «2 cm/s nach Nordosten · 5–30 m»; nur mit Werten; wo es eine Pegelstation gibt, heisst die Kachel «Strömung und Pegel» und zeigt rechts neben der Strömung den Pegel als kleine Grafik mit dem Abstand zum üblichen Stand in cm, `forecast.md`, «Seepegel»). Kein Anzug-Hinweis: In der Schweiz taucht man fast immer trocken.
   - 5-Tage-Verlauf: Index, wo vorhanden. Tage im Ausblick zeigen Wind und Regen. Jede Kachel nennt die wichtigste Begründung in einer Kurzform (`Reason_*_Short`, höchstens 14 Zeichen in allen Sprachen, z.B. «Satellit alt»), die volle Begründung steht im `title`. Schmal (bis 430 px) umbrechen die Texte mit Silbentrennung und ragen nie über die Kachel (Fund Marc, 24.10.2026). An Flussplätzen trägt eine Kachel eines künftigen Tages mit nur automatisch gerechneter BAFU-Vorhersage den Hinweis «ungeprüft». Lässt sich die Sprungschicht nicht bestimmen, steht im Profil und im Querschnitt «Sprungschicht nicht bestimmt» statt «durchmischt» (`rules-1.7`).
   - **Flussplätze** (Entscheid 19.10.2026): kein Temperaturprofil, keine Kachel «Algen», keine Texte zum See. Die Sicht-Kachel sagt «Am Fluss gibt es keinen Satellitenwert. Viel Abfluss macht das Wasser oft trüb.» Die Quellenzeile nennt nur MeteoSchweiz, DWD über Open-Meteo und BAFU. Misst die Station die Wassertemperatur, steht eine Kachel «Wassertemperatur» mit Wert, Station und Messzeit («16.6 °C · Station Rhein – Rheinfelden · gemessen 18:10», nach 2 h «Messwert veraltet»). Welche Blöcke gelten, liefert der Core (`SiteForecast.HasDepthProfile`, `HasSatellite`, `RankedSite.HasDepthProfile`). Auf der Startseite zeigt «Beste Wahl» an einem Fluss den Querschnitt ohne Temperaturen.
   - An Flussplätzen die Kachel «Abfluss» über die ganze Breite der Kacheln (`forecast.md`, «Abfluss»): Einordnung (sehr gering, gering, mittel, stark; Farbe wie der Index, wenig Abfluss ist gut) und Wert «312 m³/s», mit «i» und Legende (vier Stufen mit Grenzen in m³/s, Herkunft der Schwellen). Darunter der Trend «↗ steigt · +14 m³/s in 3 Stunden», die Station mit Uhrzeit des Messwerts («Station Rhein – Rheinfelden · gemessen 15:40», nach 2 h «Messwert veraltet»), die Kurve der letzten 48 Stunden mit dem Median gestrichelt und, wo das BAFU eine Vorhersage hat, gestrichelt fortgesetzt bis zu ihrem Ende (Legende «Vorhersage BAFU, ausgegeben 14:00» mit gestricheltem Strich, bei `unofficial` dazu «automatisch gerechnet, nicht geprüft»), darunter die Tagesmittel der letzten 7 Tage als Balken. In der Tagesleiste der 5 Tage steht an Flussplätzen pro Tag «Abfluss gering» usw.: heute nach dem Messwert wie in der Kachel, ab morgen nach dem vorhergesagten Tagesmittel. Ohne Prognose steht die Kachel unter dem Hinweis «Prognose folgt», dann mit eigener Quellenzeile «Daten: BAFU».
   - «Wetterverlauf» in derselben Kachel unter den fünf Tagen, kompakt wie bei MeteoSchweiz, im Raster von 2 Stunden: Wettersymbol nur beim ersten Schritt und bei jedem Wechsel, dazwischen eine gepunktete Linie. Wind (Pfeil in Windrichtung, km/h) alle 6 Stunden. Sonne in Minuten pro Stunde, Temperaturlinie und Regenbalken (Mittel über 2 Stunden). Nacht dunkler, vergangene Stunden schattiert, Linie bei «jetzt». Wird die Kachel zu schmal, scrollt die Grafik in der Kachel, nie die Seite. Textalternative: Zusammenfassung pro Tag (Temperatur, Regen, Wind). Nur, wenn der Lauf Stundenwerte hat.
   - Kacheln im Raster: drei je Zeile, bei zwei oder vier Kacheln zwei je Zeile, damit nie eine Kachel allein steht; der Abfluss über die ganze Breite; schmal (bis 520 px) untereinander.
   - Anordnung auf dem Desktop: links oben die Kacheln, darunter das Temperaturprofil (ohne Profil nur die Kacheln), rechts die fünf Tage mit dem Wetterverlauf. Schmal: Kacheln, Profil, fünf Tage.
   - Quellen mit Links, nur einmal unter dem Block (Entscheid Marc, 19.10.2026): «Daten: Eawag Alplakes, MeteoSchweiz und DWD über Open-Meteo, BAFU». Eawag Alplakes deckt auch die Strömung ab. Unter dem Wetterverlauf steht keine eigene Quellenzeile. Text und Adressen aus den Ressourcen (Adresse von MeteoSchweiz und BAFU in der Sprache der Seite), Links öffnen in einem neuen Tab.
   - Datenstufe als kurzer Hinweis: «Profil am Platz», «für den ganzen See», «Messstation {Name}» oder «nur Wetter».
   - **Verlauf des Index** klein im Kopf des Blocks rechts neben der grossen Zahl, über dem Label «Tauch-Index / 10» (Entscheid Marc, 19.10.2026): geglättete Linie (Mittel über 7 Tage) vom ersten gespeicherten Tag bis heute, höchstens 12 Monate, 200 px breit, hinterlegt wie die Mini-Diagramme, am Ende der Mittelwert («Ø 6.4»), darunter klein Start- und Enddatum. Regelwechsel als feiner Strich ohne Text. Zeitraum als `aria-label` und Tooltip. Erst ab zwei Tagen mit Index, sonst fehlt es (kein Hinweistext im Kopf). Ein eigener Abschnitt «Verlauf» entfällt (`forecast.md`, «Verlauf»).
   - **Meldungen** (Entscheid Marc, 22.10.2026): Knopf «Tauchgang melden» klein und umrandet im Kopf des Blocks rechts über dem Index, schmal unter dem Index. Gibt es Meldungen, steht beim Knopf ein Link «3 Meldungen» auf die Liste. Die Liste steht unter dem Raster und vor der Quellenzeile, kompakt mit einer Zeile pro Meldung (Datum, Sicht, Temperatur, Name, Prognose), der Kommentar darunter. Ohne Meldung fehlt die Liste ganz. Regeln in `dive-site.md`, «Meldungen».
   - Mini-Diagramme in den Kacheln: Sicht in Ufernähe und Algen über die letzten 30 Tage (bei weniger Tagen «seit {Datum}»), Wind (stärkster Wind pro Tag) über die 5 Prognosetage. Erst ab zwei Werten.
4. **Der Platz:** Bewertungen als kompakter Block (eine Kachel, eine Zeile pro Skala, `design-system.md`; als Fusszeile der Kachel die Projekte des SUSV als Eigenschaften (`SusvFeatures`: Signet mit «Angaben des SUSV», dann je ein Chip mit Symbol und kurzem Namen: Defibrillator (AED), Mobile Toilette, Platz verbessert, Inklusions-Tauchplatz; Entscheid Marc, 28.11.2026: «Der Platz» ist die Zusammenfassung der Eigenschaften, Texte und Karte das ausführliche Briefing, Angaben dürfen doppelt stehen); mit einer Eigenschaft erscheinen Kachel und Abschnitt auch ohne Bewertung; Schwierigkeit, Steilwand, UW-Leben, Wracks und Gegenstände, Strömung, Umgebung; nur bewertete Skalen, Wert immer auch als Zahl und Kurztext), darunter zweispaltig (Entscheid Marc, 19.10.2026): links «Unter Wasser» (`UnderwaterDescription`), rechts «Gefahren», darunter «Umgebung» (`SurroundingsInfo`) und «Restaurants und Toiletten» (`FacilitiesInfo`, Entscheid Marc, 19.10.2026; mit mobiler Toilette des SUSV zuerst die Zeile «Mobile Toilette am Platz» mit `SusvBadge`, auch ohne Text der Redaktion); schmal untereinander in dieser Reihenfolge. Die Titel der Texte im Stil der Kachel-Labels (Mono, klein, Grossbuchstaben, Cyan; «Gefahren» in Orange). Pro Skala ein «i»: Es zeigt die Legende der Skala (alle fünf Stufen mit Bedeutung aus `dive-site.md`, die aktuelle hervorgehoben). Mit der Maus beim Darüberfahren, auf Touch und mit der Tastatur per Klick, Escape oder Klick daneben schliesst. Ohne Bewertung fehlt der Block. Darunter **Fotos**: Galerie als ein Raster mit Kacheln ab 220 px, nach Abschnitt sortiert (Unter Wasser, Über Wasser, Anfahrt und Parkplatz, Einstiege, Gefahren), der Abschnitt als Label beim Foto, `srcset` mit allen Bildgrössen, `loading=lazy`, Alternativtext. Unter jedem Foto Legende, «Foto: {Fotograf}» (mit Link, falls erfasst) und Aufnahmetiefe. Ein Klick öffnet das Foto in einer Lightbox auf der Seite (`SitePhotos`, `design-system.md`). Ohne JavaScript öffnet der Link die grösste Bildgrösse in einem neuen Tab. Ohne öffentliche Fotos fehlt der Abschnitt.
5. **Gefahren:** im Abschnitt «Der Platz» rechts oben (siehe 4): Text (`HazardsInfo`), Bilder in der Galerie. Gut sichtbar, nicht eingeklappt. Bei `HasDivingBan` zuerst eine Hinweisbox «Tauchverbot» mit `DivingBanNote`.
6. **Lage und Einstiege:** Karte (Landeskarte, graue Landeskarte oder Luftbild) mit allen Einstiegen und Orten, beschriftet mit Name und Art. Sind Einstiege oder Orte erfasst, fehlt der Platzpunkt: Sie sind genauer und überdecken sich so nicht mit ihm. Ohne sie zeigt die Karte den Platz (Zoom 17, sonst passend auf alle Punkte bis Zoom 18). Die Karte erscheint immer (Titel ohne Einstiege «Lage»). Sie steht immer als eigener Abschnitt über die ganze Breite unter den Tauchbedingungen, 540 px hoch, schmal 360 px. Darunter die Einstiege als Liste. Auf der Karte liegen die Ebenen «Tiefenlinien» (swissBATHY3D, ab Zoom 13), «Skizze» (falls vorhanden) und «Schifffahrt» (falls Objekte in 500 m: Kreis von 100 m um Landungsstellen und Fahrlinien in `--color-notice-closure`, Häfen schraffiert), alle an und abschaltbar. Mit Ebene «Schifffahrt» steht unter der Karte die Zeile zur Schifffahrt mit Link auf «Tauchen und Schifffahrt» (`stories/005-tauchen-und-schifffahrt.md`). Mit Skizze steht darunter «Skizze, nicht zur Navigation» (`dive-site.md`, «Tauchskizze»). An Plätzen mit Höhenraster klebt oben links auf der Karte der Sticker «3D · Platz erkunden». Er öffnet an der Stelle der Karte die 3D-Ansicht mit Profil der Route darunter, der Knopf «Karte» führt zurück (`stories/007-platz-in-3d.md`, `design-system.md`, `Site3d`). Später: pro Einstieg Text und Bilder.
7. **Praktisch:** Kachel «Anfahrt» (EN «Getting there», FR «Accès», IT «Arrivo»; Entscheid Marc, 19.10.2026): Koordinaten, Links auf die Landeskarte, zu Google Maps und Apple Karten (die meisten navigieren damit zum Platz) und darunter der Text «Anfahrt und Parkplatz» (`ApproachInfo`); Bilder zur Anfahrt in der Galerie, Umgebung (Bewertung, Text, Bilder), Kachel «Nächste Füllstation» nach «Notfall» (Story 016: die zwei nächsten öffentlichen Stationen im Umkreis von 10 km mit Distanz, Chips und Signet des SUSV, sonst «Keine Füllstation im Umkreis von 10 km»; darunter der Link «Füllstationen nach Distanz» auf die Seite «Füllstationen» mit dem Platz als Standort), Notfall (Sanität 144, Rega 1414, Polizei 117 als drei Chips nebeneinander, Nummer gross, Name klein, je `tel:`-Link und mindestens 44 px hoch; dazu der Hinweis: bei Tauchunfall Rega 1414 mit Stichwort «Tauchunfall», die Rega verbindet mit dem Tauchmediziner von DAN Suisse. Quelle: Factsheet DAN Suisse und Rega, BAG, 06.07.2025, in der Kachel verlinkt (Italienisch eigene Fassung, sonst Deutsch). Die internationale Nummer von DAN Europe entfällt, weil in der Schweiz die Rega die Hotline ist. Mit Defibrillator des SUSV steht unter den Chips zusätzlich seine Eigenschaft (`SusvFeatures`)).
8. Buddy-Block für die Region (geplant, Phase 1).
9. Fuss mit Quellen, «Zuletzt geändert am …», Links «Tauchplatz bearbeiten» mit Stift-Symbol links und «Versionen» rechtsbündig (Bearbeiten-Modus; ohne Anmeldung zuerst zur Anmeldung und danach zurück).
10. «Zuletzt angesehen»: steht unten auf **jeder öffentlichen Seite** über dem Fuss (`RecentSites` in `PublicLayout`, Entscheid Marc, 07.12.2026), nicht nur auf der Platzseite. Die Platzseite trägt sich dabei vorne in die Liste ein. Die zuletzt besuchten Plätze als waagrechtes Karussell (Scroll-Snap) mit runden Pfeilen ‹ ›, die nur erscheinen, wenn es in ihre Richtung weitergeht; auf der Platzseite ohne den aktuellen Platz. Der Browser merkt sich nur die Slugs (`localStorage`, Schlüssel `tp_recent`, höchstens zehn). Die Kacheln zeichnet der Server mit den Werten von heute (`GetRecentSites`, `POST /{lang}/recent-sites` mit den Slugs im Body, kein Cache, nichts gespeichert; Datenschutz «Besuch»): oben das Titelbild oder ohne Titelbild Wasser und Ufer wie im Querschnitt der Startseite, ohne Band (Entscheid Marc, 07.12.2026: ein Band würde die Werte überdecken). Darauf die Werte von heute: Oberfläche, Sprungschicht von–bis in `--color-signal` und 20 m, mit Foto rechtsbündig auf einem Verlauf ins Dunkle, ohne Foto zentriert. Darunter Name, Tauch-Index von heute in der Farbe seiner Stufe, «Gewässer › Gemeinde» und die kleine Symbolleiste. Alle Kacheln gleich hoch, die angeschnittene Kachel am rechten Rand blendet aus. Gespeicherte Werte würden veralten, darum kommen sie nie aus dem Browser. Ohne JavaScript oder ohne frühere Plätze bleibt der Abschnitt verborgen. «Liste leeren» löscht die Liste.

Alle Angaben in den Abschnitten 4 bis 7 sind optional (siehe `dive-site.md`). Ein Abschnitt ohne Inhalt fehlt, ausser der Karte in Abschnitt 6. Texte kommen in der Sprache der Seite, pro Feld sonst auf Deutsch mit dem Hinweis «Dieser Text ist nur auf Deutsch verfügbar.» (`i18n.md`). Fehlen die Abschnitte 4 bis 7 ganz (keine Bewertung, kein Text, kein Foto, kein Einstieg, keine Skizze, kein Tauchverbot; `DiveSiteDetails.IsDirectoryOnly`), erscheint ein freundlicher Hinweis: «Dieser Platz ist erst im Verzeichnis. Kennst du ihn? Schreib uns.» (mit Kontaktlink).

Nach dem Speichern im Bearbeiten-Modus zeigt die Platzseite unter dem Hero ein Banner: für Mitwirkende «Danke! Dein Vorschlag ist bei der Moderation …», für Moderatoren «Gespeichert und online.» (`?gespeichert=vorschlag|online`).

### Bearbeiten-Modus

Wer einen Platz ändern will, bleibt im Design der Website (Entscheid Marc, 19.10.2026: «mehr inline, die UX ändert nicht komplett»).

- Pfad `/{lang}/tauchplaetze/{slug}/bearbeiten`, nur angemeldet, `noindex`. Kopf, Fuss, Farben und Kacheln der Website.
- Leiste oben, klebt beim Scrollen: «Bearbeitungsmodus · Deine Änderungen gehen an die Moderation» (Moderatoren: «… sind sofort online»), Knöpfe «Abbrechen» und «Vorschlag senden» bzw. «Speichern und freigeben». Unterer Rand in `--color-signal`.
- Abschnitte in der Reihenfolge der Platzseite:
  1. **Name und Ort:** Name, «Auch bekannt als», Gemeinde, Kanton. Das Gewässer steht nur zur Info, es ändert die Moderation. Darunter die Koordinate des Platzes: Klick in die Karte oder Breite und Länge.
  2. **Wichtige Hinweise:** Liste der Hinweise mit Art (Info, Warnung, Sperrung), «gültig ab», «gültig bis» (Kalender, leer erlaubt), «jedes Jahr» und Text pro Sprache (Tabs). Der Rand links zeigt die Farbe der Art. ↑ und ↓ ändern die Reihenfolge, «Entfernen» löscht den Hinweis, «Hinweis hinzufügen» legt einen neuen an. Siehe `dive-site.md`, «Hinweise».
  3. **Der Platz:** maximale Tiefe, Zugang, Eigenschaften als Chips, die sechs Bewertungen als Stufen 1 bis 5 oder «keine», jede mit dem «i» und der Legende aus `dive-site.md`.
  4. **Texte:** Tabs DE, EN, FR, IT mit Unter Wasser, Gefahren, Anfahrt, Umgebung, Einrichtungen.
  5. **Lage und Einstiege:** die grosse Karte mit Tiefenlinien. Darüber die Werkzeuge als Knöpfe in Gruppen: Einstiege und Orte (Ein- und Ausstieg, Einstieg, Ausstieg, Parkplatz, Toilette …), Skizze: Symbole, Linien, Flächen. Ein Werkzeug wählen und in die Karte klicken setzt einen Punkt; für die Tastatur setzt «In der Kartenmitte setzen» ihn in die Mitte (die Karte verschiebt man mit den Pfeiltasten); Linien und Flächen enden mit «Fertig» oder Doppelklick, Escape bricht ab. Punkte lassen sich ziehen. Darunter zwei Listen («Einstiege und Orte», «Tauchskizze»): Wählen klappt das Element auf, mit Art, Koordinate (Breite und Länge als Alternative zum Klick), Name und Beschreibung bzw. Tiefe und Beschriftung pro Sprache (Tabs). Einstiege lassen sich nach oben und unten schieben (der erste ist der Hauptzugang). «Entfernen» löscht das Element; Fotos eines entfernten Einstiegs verlieren ihren Einstieg. Alles geht mit der Tastatur. Die Knöpfe ↑ und ↓ nennen das Element im `aria-label`.
  6. **Fotos:** Hochladen mit Fotograf (Vorgabe: Anzeigename), Link, Abschnitt, Tiefe und der Bestätigung der Rechte; der Knopf «Fotos wählen» ist erst danach aktiv. Die Fotos der Version als Liste mit Vorschau (private über den geschützten Endpunkt), Abschnitt, bei «Einstieg» der Einstieg, Titelbild (Radio), Reihenfolge, «Aus der Version nehmen». Eigene private Fotos (Moderation: alle) haben «Angaben» (Fotograf, Link, Tiefe, Legende und Alternativtext pro Sprache, sofort gespeichert) und «Löschen» mit Rückfrage. Darunter weitere Fotos des Platzes zum Hinzufügen.
  7. **Nur Moderation** (nur für Moderatoren an Flussplätzen): die drei Schwellen des Abflusses in m³/s («Gering ab», «Mittel ab», «Stark ab»), Dezimalzahl mit Punkt oder Komma. Leer: Die Einordnung kommt aus dem Median.
  8. **Zu deiner Änderung:** Kommentar für die Moderation.
- Hat die Person dort einen offenen Vorschlag, steht oben der Hinweis mit Link auf «Meine Vorschläge».
- Speichern nutzt `ProposeChange` wie der Editor. Fehler stehen oben, «keine Änderung» als Hinweis. Danach die Platzseite mit Banner.
- Alle Links laden die ganze Seite, weil die anderen Seiten statisch sind.

### Neuer Platz

- Pfad `/{lang}/tauchplaetze/neu`, nur angemeldet, `noindex`. Einstieg: Satz «Fehlt ein Platz? Neuen Platz vorschlagen» im Kopf des Verzeichnisses (für alle sichtbar, ohne Anmeldung zuerst zur Anmeldung) und Eintrag im Kontomenü.
- Felder: Name, Gewässer, Gemeinde, Kanton; Koordinate per Klick in die Karte (mit Tiefenlinien) oder als Breite und Länge (die Karte folgt); Kommentar für die Moderation (wird nicht veröffentlicht). Ein Platz im Verzeichnis braucht nicht mehr (siehe `vision.md`, «Verzeichnis zuerst»).
- **«Weisst du noch mehr über den Platz?»** (freiwillig, Entscheid Marc, 30.11.2026): Wer einen Platz vorschlägt, kennt ihn. Ob wir die Person wieder erreichen, ist offen. Darum fragt das Formular gleich nach dem Wissen, ohne Pflichtfelder:
  - Texte in der Sprache der Seite: Unter Wasser, Anfahrt und Parkplatz, Gefahren, Umgebung, Restaurants und Toiletten. Kurze Hilfen nennen Beispiele. Die Moderation ergänzt und übersetzt.
  - Max. Tiefe, Zugang, Eigenschaften und die Bewertungen, mit denselben Feldern wie der Bearbeiten-Modus.
  - Einstiege, Fotos, Hinweise und Skizze bleiben im Bearbeiten-Modus nach der Freigabe. So bleibt das Formular kurz.
- **Aufbau** (Entscheid Marc, 30.11.2026): Oben stehen nur Grunddaten und Lage. Darunter trennt eine Linie in Cyan den freiwilligen Teil mit dem Titel «Weisst du noch mehr über den Platz?». Danach folgen Texte, Bewertungen und am Schluss der Kommentar mit dem Knopf «Vorschlag einreichen» (Moderatoren: «Platz anlegen»).
- **Schwebender Knopf:** Rechts unten erscheint ein zweiter Knopf «Vorschlag einreichen», sobald der Titel des freiwilligen Teils einmal im Bild war. Wer ihn nutzt, hat die Pflichtfelder hinter sich und den freiwilligen Teil gesehen. Ist der Knopf am Ende sichtbar, verschwindet der schwebende Knopf.
- Die Koordinate ist Pflicht: Ohne Klick oder Eingabe sendet die Seite nicht und zeigt den Fehler am Feld «Lage». Der Core lehnt einen Vorschlag ohne Koordinate mit `MissingLocation` ab. Eine Prüfung der Distanz zum Gewässer gibt es bewusst nicht: Ein Gewässer hat nur einen Mittelpunkt, und bei Flüssen und grossen Seen sagt die Distanz dazu nichts. Die Moderation prüft die Lage.
- Sobald die Koordinate steht, zeigt die Seite öffentliche Plätze im Umkreis von 300 m mit Distanz und Link (neuer Tab), damit niemand einen Platz doppelt vorschlägt.
- Speichern nutzt `ProposeDiveSite`. Mitwirkende landen auf «Meine Vorschläge» mit «Danke! Dein Vorschlag … ist eingereicht.», Moderatoren im Editor des neuen Platzes.

### Verzeichnis

Filter «Inklusion» bei den Eigenschaften: Plätze mit bestätigtem Eintrag `InclusiveSite` des SUSV (`stories/004-susv-projekte-nach-thema.md`).

Die Seite «Tauchplätze» ist der **Finder**: «Welcher Platz passt zu mir, oder wo ist der Platz XY?» Sie grenzt sich ab von der Prognose («Wo tauche ich heute?», Rangliste nach Index) und von der Gewässer-Übersicht («Was ist los an meinem See?», Stöbern nach See).

- **Kopf:** Titel, «{n} Plätze an {m} Gewässern», ein Satz zur Suche.
- **Suche:** ein Feld für Name, weitere Namen, Gemeinde und Gewässer (alle Sprachen, ohne Gross-/Kleinschreibung, Umlaute und Akzente: «zurich» findet «Zürichsee»). Ein GET-Formular, die Seite bleibt Static SSR.
- **In meiner Nähe:** Knopf nur mit JavaScript und Standort im Browser. Die Koordinate kommt auf zwei Dezimalen gerundet (rund 1 km) in die URL (`lat`, `lng`). Die Liste sortiert dann nach Distanz und zeigt sie. Ein Chip «In der Nähe ×» entfernt den Standort. Er sagt nicht «deiner», weil ein geteilter Link den Standort eines anderen trägt. Mit `ort` nennt er den Ort: `?lat=47.38&lng=8.54&ort=Zürich` zeigt «In der Nähe von Zürich ×» (höchstens 60 Zeichen). So lassen sich Antworten wie «Einsteiger-Plätze um Zürich» als Link teilen.
- **Eigenschaften als Chips:** Wrack (Wracks ≥ 2), Ausbildung, Fluss, Höhle, Inklusion. Mehrere gelten zusammen. Mit JavaScript schickt ein Klick das Formular gleich ab.
- **Auswahl nach Bewertungen** (Entscheid Marc, 13.12.2026), je «alle» oder ein Wert: Schwierigkeit (Einsteiger, Fortgeschrittene, Erfahrene), Strömung (keine oder schwach, mässig, stark), UW-Leben, Steilwand und Umgebung (ab dem Kurztext von Stufe 2, 3 oder 4, z.B. «ab «typisch»»), maximale Tiefe (bis 20 m, bis 40 m, tiefer als 40 m). Ein Platz ohne den Wert fällt weg. Parameter: `schwierigkeit`, `stroemung`, `leben`, `wand`, `umgebung`, `tiefe`; leere Felder lässt JavaScript aus der URL weg. Alte Links mit `f=wall` gelten als Steilwand ab 3, `f=beginner` als Einsteiger.
- **Schmal** (bis 640 px) liegen Chips und Auswahl hinter dem Knopf «Filter» (mit Zahl der aktiven Filter). Mit aktiven Filtern ist er offen.
- **Sortierung:** Index heute (ohne Index am Ende), alphabetisch, mit Standort Distanz.
- **Liste:** 30 Plätze pro Seite mit Name (dazu dezent die weiteren Namen), Gemeinde · Gewässer, Eigenschaften und Tiefe, Index heute, Distanz (mit Standort), Badge «Gesperrt» oder «Warnung». Seitenlinks behalten Suche und Filter.
- **Karte:** alle Treffer, nahe Plätze als Gruppe mit Anzahl (Leaflet.markercluster). Desktop rechts neben der Liste und beim Scrollen sichtbar, schmal per Umschalter «Liste | Karte».
- **Leer:** «Keine Plätze gefunden» mit Link «Suche ohne Filter».
- **Gewässer:** keine Pillen mehr. Link «Nach Gewässer stöbern» zur Gewässer-Übersicht. Alte Links mit `?gewaesser={slug}` filtern weiter auf das Gewässer und zeigen es als entfernbaren Chip.
- URL-Parameter: `q`, `f` (mehrfach: `wall`, `wreck`, `beginner`, `training`, `river`, `cave`, `inclusive`), `sort` (`index`, `name`, `distance`), `page`, `lat`, `lng`, `gewaesser`. Ungültige Werte (z.B. `page=abc`, `lat=x`, ein unbekanntes Gewässer) gelten als nicht gesetzt, nie als Fehler.
- **Grenze:** Die Suche lädt alle öffentlichen Plätze in den Speicher und filtert dort (`FindDiveSites`). Das reicht bis etwa 2000 Plätze. Darüber kommen Suche, Filter und Paging in die SQL-Query.
- **Output Cache:** wie die übrigen öffentlichen Seiten, pro Kombination der Parameter (`architecture.md`, «Caching»).

### Füllstationen

Seite «Füllstationen» (Story 016), Punkt im Kopf nach «Gewässer». Aufbau wie das Verzeichnis.

- **Kopf:** Titel, «{n} Füllstationen in der Schweiz», ein Satz, Link «Fehlt eine Füllstation? Vorschlagen» zum Formular für neue Stationen.
- **Suche:** Name und Ort, «In meiner Nähe» wie im Verzeichnis.
- **Filter** (Chips, mit JavaScript gleich abgeschickt): Region (Grossregion des BFS aus dem Kanton), Gase (mehrere gelten zusammen), Zugang und Betreiber (je eines der gewählten), «Aussenfüllanlage». Parameter: `q`, `region`, `gas` (mehrfach: `air`, `nitrox`, `trimix`, `oxygen`, `argon`), `zugang` (`public`, `members`, `unknown`), `betreiber` (`shop`, `club`, `other`), `aussen=1`, `lat`, `lng`, `ort`, `page`. Ungültige Werte gelten als nicht gesetzt. Bis 640 px stehen die Filter zugeklappt hinter dem Knopf «Filter» mit der Zahl der gewählten, wie im Verzeichnis (`FilterPanel`).
- **Sortierung:** alphabetisch, mit Standort nach Distanz.
- **Liste:** 30 pro Seite. Vor dem Namen ein rundes Symbol: Form nach Betreiber (Shop, Club, anderer), Farbe nach Zugang wie auf der Karte (Entscheid Marc, 24.12.2026). Daneben Name mit Signet des SUSV, «Betreiber · Ort Kanton», Chips für Zugang, Aussenfüllanlage und Gase, Distanz mit Standort. Mit festen Füllzeiten eine Zeile «Jetzt offen · bis 18:30», «Geschlossen · öffnet heute um 14:00» oder «… öffnet Montag um 09:00», in genau einer Woche mit Datum («Donnerstag, 31.12.»). Ein Ende um Mitternacht heisst überall 24:00 (`OpenState`, auch in der Kachel der Platzseite und auf der Seite der Station; ohne JavaScript fehlt sie). Was nicht bekannt ist, steht nicht in der Liste und nicht in der Kachel der Platzseite.
- **Karte:** alle Treffer in Gruppen. Farbe nach Zugang: für alle Cyan, für Mitglieder Orange, unbekannt grau.

**Seite einer Station:** Titel, Ort, Chips, Vermerk des SUSV («Angaben des SUSV» oder «Grundlage: SUSV» mit Signet und Link), bei Angaben aus OSM der Vermerk der ODbL. Daneben rechts die Karte, so hoch wie der Kopf (mobil darunter). Mit Titelbild steht es als Hero über die ganze Breite über dem Kopf; die weiteren Bilder als Galerie unter dem Inhalt links. Ohne Titelbild kein Hero. Links: Hinweis «Füllen nur für Mitglieder» mit «Mitglied werden», Text des SUSV, Gase und Preise, Öffnungszeiten der Füllanlage und beim Shop des Shops (Wochenplan mit zusammengefassten Tagen, kommende Ausnahmen, Bemerkung), darunter einmal der Stand für Preise und Zeiten mit Hinweis nach 12 Monaten, Zugang, Voraussetzungen, Anleitung. Ein Abschnitt ohne Angaben fehlt. Fehlen Zugang, Gase, Preise oder Füllzeiten, steht das einmal am Schluss: «Noch nicht erfasst: …» mit dem Link «Ergänzen» (Entscheid Marc, 24.12.2026). Rechts: Anfahrt mit Koordinate und Links zu Google Maps und Apple Karten, Kontakt (Website, Kontaktseite). Ohne Kontaktseite stehen dort «E-Mail anzeigen» und «Telefon anzeigen»: Die Angabe kommt erst auf Klick vom Server (Entscheid Marc, 25.12.2026). Unten «Angaben stimmen nicht mehr?» mit «Füllstation bearbeiten» (Konto) und «Schreib uns» (Kontaktformular), «Versionen» und «Angaben ohne Gewähr». Eine unbekannte Station, ein Entwurf und eine archivierte Station ergeben 404.

**Füllstation bearbeiten** (`/{lang}/fuellstationen/{slug}/bearbeiten`) und **neue vorschlagen** (`/{lang}/fuellstationen/neu`): nur angemeldet, `noindex`, im Design des Bearbeiten-Modus der Plätze. Auch die Moderation bearbeitet hier (Entscheid Marc, 23.12.2026). Ein gemeinsames Formular (`StationFields`): Name und Ort mit Karte; Zugang mit Aussenfüllanlage, bei Mitgliedern der Link «Mitglied werden»; Kontakt über einen Link (Standard) oder über E-Mail und Telefon, dann mit Hinweis auf den Vorzug des Links und der Bestätigung, dass der Betreiber die Angaben selbst veröffentlicht; Öffnungszeiten der Füllanlage und des Shops (`HoursEditor`: «Rund um die Uhr» oder Zeitfenster pro Wochentag, Montag bis Freitag übernehmen, Ausnahmen mit Datum); Gase als Chips, darunter pro Sprache Preis je Gas, das Häkchen «Preise und Zeiten geprüft» gleich bei den Preisen und die Texte mit einfachem Markdown, Vorschau und «Automatisch übersetzen». Die Zeiten des Shops erscheinen nur bei einem Shop. Das Häkchen setzt das Datum der Prüfung und gilt für die ganze Station, nicht pro Sprache. Beim Vorschlagen gibt es nur die Sprache der Seite, und ab der Koordinate stehen Stationen in der Nähe. Fotos (`cms.md`, «Medien») lassen sich nur beim Bearbeiten hochladen.

### Gewässer-Übersicht

Use-Case: stöbern nach See («Was ist los an meinem See?»). Die Suche nach Eigenschaften und Nähe gehört zu «Tauchplätze».

- **Gruppen** (Regel im Core, `GetWaterBodyGroups`):
  1. «Die grossen Seen»: Seen mit mindestens 8 veröffentlichten Plätzen, als grosse Kacheln (Art, Name, Zahl der Plätze, Index heute, Tendenz, nächste Tage).
  2. Die übrigen Seen nach Grossregion des BFS, Name der Region als Überschrift (Genferseeregion, Espace Mittelland, Nordwestschweiz, Zürich, Ostschweiz, Zentralschweiz, Tessin). Die Region eines Sees ist die des Kantons mit den meisten seiner Plätze, bei Gleichstand das Kantonskürzel alphabetisch zuerst.
  3. «Flüsse»: alle Flüsse.
  4. «Weitere Gewässer»: Seen ohne Platz mit Kanton.
  Leere Gruppen fehlen. In jeder Gruppe nach Zahl der Plätze, dann nach Name.
- Ausser den grossen Seen stehen die Gewässer als kompakte Liste (Name, Zahl der Plätze, Index heute mit Pfeil), auf breiten Bildschirmen in zwei Spalten.
- **Index heute** pro Gewässer: der Median aller Plätze (`forecast.md`, «Verlauf»), in den Farben des Index, wie auf der Gewässerseite. Ohne Index heute steht «–». Ein Satz unter dem Lead erklärt die Zahl. Er fehlt, wenn kein Gewässer einen Index hat. Die Reihenfolge richtet sich nicht nach dem Index.
- **Tendenz und nächste Tage** (Entscheid Marc, 24.12.2026): Kacheln zeigen neben der Zahl Pfeil und Wort («↗ Eher besser», «→ Etwa gleich», «↘ Eher schlechter») und unten die nächsten Tage mit Index («Fr 6.8»). Die Listen zeigen nur den Pfeil neben der Zahl, bei «Etwa gleich» keinen. So fällt auf, wo sich etwas ändert.
- Oben eine Sprungnavigation zu den Gruppen (Anker `#largelakes`, `#region-ticino` …).
- Zwei Spalten ab 960 px: links die Gruppen, rechts die Karte mit allen beschrifteten Gewässern. Die Karte bleibt beim Scrollen sichtbar. Schmal: zuerst die Gruppen, darunter die Karte.
- Ein Klick auf eine Beschriftung öffnet die Gewässerseite.

### Gewässerseite

- Kopf mit See-Name und aktueller Oberflächentemperatur.
- Unter dem Kopf zwei Kacheln (Story 014), links **Die nächsten Tage** (aufgebaut wie die Prognose eines Platzes: Tendenz «Eher besser», «Etwa gleich» oder «Eher schlechter», gross der Median des ersten Tags mit kleiner Verlaufslinie, Achse auf den Wertebereich zugeschnitten, mindestens 2 Punkte hoch, darunter die Tagesleiste mit Median, Balken und dem häufigsten Grund der Plätze, z.B. «Wind»; Farben des Index), rechts **Steckbrief** (maximale Tiefe, Fläche, Seespiegel, Stausee mit Staumauer und Jahr, Zuflüsse und Abfluss, höchstens vier, dann «und n weitere», Grund, «Bekannt für», Link «Mehr auf Wikipedia» und «Fakten: Wikidata»; jede Zeile nur mit Wert). Breit nebeneinander, schmal untereinander. Fehlt eine Kachel, nimmt die andere die ganze Breite. Hat das Gewässer nur den Link auf Wikipedia (meist Flüsse), steht statt des Steckbriefs nur der Link. Ohne Werte fehlt die Kachel.
- Temperaturverlauf und Klarheitstrend.
- «Jahr über Jahr» (unter der Karte): Median des Tauch-Index aller Plätze pro Tag, Januar bis Dezember, eine Linie pro Jahr (gemittelt über 7 Tage). Das aktuelle Jahr in `--color-primary`, frühere in `--color-border-strong`. Ohne zwei Werte fehlt der Abschnitt.
- Die Plätze des Gewässers wie im Verzeichnis (eine spezialisierte Platzliste, Entscheid Marc, 13.12.2026): dieselben Filter, Legende der Symbole, Sortierung nach Index heute oder Name, Kacheln mit Symbolen, 30 pro Seite mit Seitenlinks. Parameter wie im Verzeichnis (`?schwierigkeit=einsteiger&f=wreck&sort=name`). Liste und Karte zeigen nur die passenden Plätze. Ohne Treffer «Keine Plätze gefunden.» und ein Link zu allen Plätzen. Ohne JavaScript ein Knopf «Filtern». Canonical ohne Filter.
- Karte mit den Plätzen der Liste.
- **See in 3D** (24.12.2026, 19 Seen mit swissBATHY3D): Auf der Karte liegt der gleiche Sticker «3D» wie bei einem Platz, mit dem Text «See erkunden» (`design-system.md`, `Stage3d`). Er öffnet ein drehbares Modell des ganzen Sees an der Stelle der Karte, «Karte» führt zurück. Die Daten lädt der Browser erst beim Klick.
  - Die Farbe zeigt die Tiefe, für alle Seen gleich: hell im Flachen, dunkel in der Tiefe, mit Tiefenlinien. Steile Ufer bis 40 m Tiefe leuchten hell: fliessend ab 25° Neigung, ganz hell ab 50° (Wand). Regeln in `data-sources.md`, «Modell eines ganzen Sees».
  - Plätze der Liste als Punkte mit Name und Index heute. Ein Klick öffnet den Platz. Verdeckte Namen erscheinen beim Überfahren und mit der Tastatur. Auf Touch zeigt der erste Tipp den Namen, der zweite öffnet den Platz.
  - Grosse Zu- und Abflüsse als Pfeile mit Namen, dazu die tiefste Stelle und ein Kompass.
  - Unter dem Modell stehen die Legende, die Überhöhung der Tiefe («Tiefe 4× überhöht», je nach See 2- bis 5-mal; bis 12-mal wirkten flache Ufer wie Wände, Marc, 24.12.2026) und der Hinweis, dass einzelne Wände fehlen. Beim Zürichsee steht dort, dass der Obersee fehlt, beim Lago Maggiore, dass nur der Schweizer Teil zu sehen ist.
  - Ohne WebGL oder ohne Modell bleibt nur die Karte.

### Moderation (`/admin`)

- Nur Moderatoren und Admins. Eigenes Layout mit Seitenleiste, gleiche dunkle Farbwelt (MudBlazor). Bis 960 px Breite ersetzt ein Menü-Knopf (☰) rechts im Kopf die Seitenleiste wie auf der Website. Er öffnet die Seitenleiste von rechts über dem Inhalt, mit Name und «Zur Website» am Ende. Nach einem Link schliesst sie wieder.
- Navigation: Übersicht, Plätze, Gewässer, Vorschläge, Meldungen, SUSV, für Moderatoren ohne Admin-Rolle «Konten» (sperren), dazu «Meine Vorschläge» (führt ins Profil der Website). Für Admins folgt die Gruppe «Plattform» (offen): Konten, Prognose, Jobs, Mail-Queue, Inhalt, Analyse.
- Übersicht (`/admin`): Kacheln für Plätze und offene Vorschläge. Admins sehen darunter den Abschnitt «Plattform» mit Konten (Zahl der gesperrten), letztem Prognose-Lauf, Mail-Queue mit Dead-Letter und Jobs mit Fehler (Entscheid Marc, 09.12.2026: eine Übersicht statt zwei). Darunter der Verkehr der letzten 60 Minuten und der letzten 24 Stunden mit Markern für Deploys, neu geladen alle 30 Sekunden (Story 012), und ein Link zur Analyse, ohne Kachel.
- Platzliste mit Ausbaustufe als Badge. Schnellerfassung mit Karte.
- Details in `cms.md`.

### Meine Vorschläge (Profil)

- Im Profil der Website (`/{lang}/account/proposals`), Navigation des Kontos. Static SSR.
- Pro Vorschlag: Platz (Link auf die Platzseite, wenn öffentlich), Nummer, Status, eingereicht und geprüft am, eigener Kommentar, bei Ablehnung die Begründung in `--color-signal`. Link «Vergleich» auf die Versionen.
- «Zurückziehen» bei wartenden: ein Formular für die Liste, der Knopf trägt die Version.

### Plattform (`/admin/plattform`)

- Nur Admins. Teil des Admin-Bereichs: dasselbe Layout wie die Moderation, eigene Gruppe «Plattform» in der Seitenleiste (Entscheid Marc, 09.12.2026).
- Kopf des Admin-Bereichs: Logo wie auf der Website, daneben «tauchplaetze.ch · Admin» in allen Sprachen (Entscheid Marc, 09.12.2026: gilt für Moderation und Plattform).
- Keine eigene Übersicht: Die Kacheln stehen auf der Übersicht unter `/admin` (siehe oben).
- Liefert der Core nichts (zum Beispiel ohne Recht), zeigt jede Seite eine Meldung statt eines Ladebalkens.
- **Prognose:** Kacheln letzter Lauf (Status als farbiger Chip, Zeit, während des Laufs Fortschritt «40 von 318 Plätzen, 120 Calls bisher»), nächster Lauf nach Zeitplan, Bilanz der letzten 7 Tage (erfolgreich, Teilerfolg, fehlgeschlagen), mittlere Dauer. Darunter die Läufe als Tabelle (Start, Dauer, Status, Calls, Fehler), 20 pro Seite, Schalter «Nur Läufe mit Fehlern». Die Zahl der Fehler klappt die Gruppen auf («alplakes · 3 × Timeout»), jede Gruppe mit den betroffenen Keys und den vollständigen Meldungen. Läuft ein Lauf, lädt die Seite alle 5 s neu, sonst nicht.
- **Konten:** Liste mit Rollen und Sperre; der Name führt auf die Detailseite mit Angaben links und rechts Rollen (Schalter) und Aktionen (Knöpfe, gefährliche in Rot, mit Rückfrage). Details in `cms.md`, «Konten auf der Plattform».
- **Mail-Queue:** Zwei Kacheln mit Zählern (in der Queue, Dead-Letter, rot umrandet, sobald nicht leer), Knöpfe «Alle erneut senden» und «Alle löschen», darunter die Dead-Letter-Mails als aufklappbare Liste mit Details und Knöpfen pro Mail. Löschen fragt nach.

## Zustände

| Zustand | Darstellung |
|---|---|
| Prognose veraltet (> 30 h) | Hinweis mit Datenalter über der Rangliste |
| Kein Index für einen Platz (Datenstufe 1 ohne Satellit) | Wind und Regen ohne Index, Hinweis «nur Wetterdaten» |
| Tag im Ausblick | Wind und Regen ohne Index, Zusatz «Ausblick» |
| Satellitenwert älter als 14 Tage | Klarheit «unbekannt», Datum des letzten Bilds |
| Prognose ausgeschaltet (Datenstufe 0) | kein Bedingungsblock, nur Dokumentation |
| Keine Plätze im Umkreis | Vorschlag, den Umkreis zu vergrössern |
| Text nur auf Deutsch | dezenter Hinweis über dem Text |
| Automatisch übersetzt | dezenter Hinweis «automatisch übersetzt» |
| Platz archiviert | 410 oder Weiterleitung zur Gewässerseite |
| Platz gesperrt (Hinweis `Closure`) | Banner in Korallenrot oben auf der Platzseite, Badge im Verzeichnis, nicht in der Rangliste |

## Barrierefreiheit

- Kontrast mindestens 4.5:1 für Text, 3:1 für grosse Schrift und Bedienelemente.
- Echte Elemente: `<button>`, `<a href>`, `<input>` mit `<label>`.
- Diagramme mit Textalternative (`role="img"` und `aria-label` aus Ressourcen) und den Werten zusätzlich als Text.
- Farbe nie als einzige Information: Index immer auch als Zahl.
- Touch-Ziele mindestens 44 px.
- Tastaturbedienung vollständig. Sichtbarer Fokus.
- `prefers-reduced-motion` respektieren.

## Ton der Texte

- Du-Form in allen Sprachen, wo üblich (DE: du, FR: tu bzw. neutral, IT: tu, EN: neutral).
- Kurz, freundlich, von Tauchern für Taucher.
- Keine Übertreibungen bei der Prognose («gute Bedingungen erwartet», nicht «perfekte Sicht garantiert»).
