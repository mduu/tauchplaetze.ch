# Story 009: Instagram mit dem besten Platz des Tages

**Status:** 📝 geplant. Voraussetzung: Marc legt das Konto an.

## Ziel

tauchplaetze.ch erreicht Taucher dort, wo sie heute unterwegs sind. Ein Instagram-Konto zeigt jeden Morgen den besten Platz des Tages und am Freitag den Ausblick aufs Wochenende. Dazu kommen von Hand Bilder zu neuen Funktionen und aus der 3D-Ansicht.

Vor der Umsetzung entstand eine Skizze von Story und Feed-Post mit Beispielwerten. Sie liegt als Artifact bei Marc. Die Beschreibung unten gilt.

## Inhalte

- **Story «Bester Platz heute»**, automatisch, täglich nach dem Prognose-Lauf. Story statt Feed: Tagesinfos verschwinden nach 24 Stunden, ein Feed mit jeden Tag demselben Bild wirkt wie ein Bot.
- **Feed «Ausblick aufs Wochenende»**, automatisch am Freitag: die drei besten Plätze für Samstag und Sonntag.
- **Feed von Hand:** neue Funktionen, Bilder aus der 3D-Ansicht. Nicht Teil dieser Story.
- **Nur bei guten Bedingungen:** Liegt der beste Platz unter 7.0, postet der Job nichts. Am Wochenende gilt dasselbe für den Ausblick (weniger als drei Plätze ab 7.0: nur die guten, keiner: kein Post).

## Bilder

Farben und Schriften wie die App und die Widgets (Story 008): Fläche `--color-bg`, Karten `--color-surface` mit Rand `--color-border`, Index in der Farbe seiner Stufe (`--color-index-*`), Sprungschicht in `--color-signal`. Bricolage Grotesque für Namen und Zahlen, IBM Plex Mono für Labels in Grossbuchstaben, IBM Plex Sans für Text.

- **Story** (1080 × 1920), oben und unten Rand für die Bedienelemente von Instagram:
  - Oben das Titelbild des Platzes (`HeroMediaId`) über die ganze Breite, gut 40 % der Höhe, mit «Foto: {Fotograf}». Unten im Bild, auf einem Verlauf ins Dunkle für die Lesbarkeit: Label «Bester Platz heute · Do 03.12.», Name des Platzes gross, Ort und See. Ohne Titelbild (oder ohne Erlaubnis, siehe unten) eine Fläche in `--color-lake-epilimnion` mit derselben Schrift.
  - Karte mit dem Index sehr gross, daneben Wasser (Temperatur an der Oberfläche), Sicht, Sprungschicht von–bis.
  - Querschnitt wie `LakeCrossSection` mit Band der Sprungschicht und «darunter oft klarer».
  - Ein Satz aus den Gründen der Prognose, etwa «Ruhiger See, gute Sicht.»
  - Unten «tauchplaetze.ch» und die Pille «Alle Plätze · Link im Profil».
- **Feed** (1080 × 1350, Format 4:5):
  - Label «Ausblick · Sa 05. und So 06.12.», Titel «Wo tauchen wir am Wochenende?».
  - Drei Karten: Index gross, Name, See, Sicht und Sprungschicht, rechts der Tag (SA/SO).
  - Unten «tauchplaetze.ch» und «Prognosen sind Indikatoren, ohne Gewähr.»
- **Titelbild und Rechte (offen):** Beim Hochladen erlauben die Fotografen, dass tauchplaetze.ch das Foto mit Namensnennung *zeigt*. Ob das Instagram einschliesst, ist nicht klar. Bis Marc entscheidet: nur Titelbilder von Marc selbst. Möglich später: eine eigene Zustimmung beim Hochladen («auch in den Kanälen von tauchplaetze.ch, etwa Instagram») und ein Flag am Foto. Bestehende Fotos nur mit nachträglicher Zustimmung.
- Sprache: Deutsch. Die Texte kommen aus den Ressourcen (`ForecastStrings`, `SharedStrings`), damit später weitere Sprachen möglich sind.
- **Bildtext:** Platz, See, Index, Sicht, Sprungschicht, «Link im Profil» und wenige Hashtags (etwa `#tauchen #tauchenschweiz #scubadiving` und der See). Links sind im Bildtext nicht klickbar.

## Technik

- **Konto:** Instagram als Business- oder Creator-Konto. Marc legt es selbst an und verbindet es mit einer App im Meta-Entwicklerportal (Instagram API mit Instagram Login, Berechtigung zum Veröffentlichen). Für das eigene Konto reicht der Zugang ohne Prüfung durch Meta.
- **Token:** lange gültiger Token (60 Tage) im Key Vault (`Instagram--AccessToken`). Der Job erneuert ihn vor Ablauf. Ohne Token oder mit `Instagram:Enabled = false` (lokal) postet die App nichts.
- **Ablauf:** Ein Command im Core (`PublishInstagramStory`, `PublishInstagramWeekend`) liest den besten Platz wie die Startseite (`GetBestSites`), zeichnet das Bild, legt es in Blob Storage (öffentlich lesbar, `social/{datum}-story.jpg`) und veröffentlicht es über die Content Publishing API. Der Worker ruft den Command nach dem Prognose-Lauf auf.
- **Bild:** JPEG, serverseitig gezeichnet (etwa mit SkiaSharp) mit den Schriften der App. Kein Browser auf dem Server.
- **Idempotenz:** Pro Tag höchstens eine Story, pro Woche höchstens ein Ausblick. Der Command merkt sich den letzten Post (`JobRuns` oder eigene Zeile) und postet bei einem zweiten Lauf am selben Tag nicht noch einmal.
- **Fehler:** Scheitert Instagram, loggt der Job und versucht es im nächsten Lauf. Kein Retry in einer Schleife. Ein Fehler blockiert nie die Prognose.
- **Grenzen der API:** einige Dutzend Posts pro Tag. Mit höchstens zwei Posts pro Tag kein Thema.
- **Kosten:** ein Bild pro Tag in Blob Storage, ein bis zwei Aufrufe pro Tag bei Instagram. Praktisch keine.
- **Datenquellen:** Die Werte stammen aus unserer Prognose. Wo eine Quelle eine Angabe verlangt (etwa Alplakes), gehört sie in den Bildtext.

## Specs

Mit der Umsetzung nachziehen: `specs/forecast.md` (Job), `specs/infrastructure.md` (Key Vault, Blob-Pfad), `specs/data-sources.md` (Instagram als Ziel, Bedingungen von Meta).
