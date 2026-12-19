# Story 009: Instagram mit dem besten Platz des Tages

**Status:** ✅ umgesetzt und in Betrieb. Die ersten Posts (Story und Ausblick) erschienen am 04.12.2026.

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
  - Karte mit dem Index sehr gross, daneben Wasser (Temperatur an der Oberfläche), Sicht als Meterbereich der Stufe des Sicht-Indikators («6–10 m») und Sprungschicht von–bis. Ist die Sicht unbekannt, steht dort der Wind.
  - Querschnitt wie `LakeCrossSection` mit Band der Sprungschicht und «darunter oft klarer».
  - Die kurzen Gründe der Prognose (`Reason_*_Short`), etwa «ruhig · klar · unten klarer».
  - Unten «tauchplaetze.ch» und die Pille «Alle Plätze · Link im Profil», darunter klein die Quellen («Daten: Eawag Alplakes, Copernicus Sentinel, Open-Meteo, BAFU»).
- **Feed** (1080 × 1350, Format 4:5):
  - Label «Ausblick · Sa 05. und So 06.12.», Titel «Wo tauchen wir am Wochenende?».
  - Drei Karten: Index gross, Name, Ort und See, Sicht und Sprungschicht, rechts der Tag (SA/SO).
  - Unten «tauchplaetze.ch» und «Prognosen sind Indikatoren, ohne Gewähr.», darunter die Quellen.
- **Titelbild und Rechte** (Entscheid Marc, 04.12.2026): Die Bestätigung beim Hochladen schliesst neu die eigenen Kanäle von tauchplaetze.ch ein, etwa Instagram (Flag `ChannelsAllowed`). Bestehende Fotos: Die Migration setzt das Flag nur bei eigenen Fotos der Admins (Name beim Foto gleich Anzeigename, keine Quelle). Fotos anderer Personen erst nach ihrer Zustimmung, dann setzt die Moderation das Häkchen im CMS. Ohne Flag zeigt die Story die Fläche ohne Foto.
- Sprache: Deutsch. Die Texte kommen aus den Ressourcen (`ForecastStrings`, Keys `Social_*`) in vier Sprachen, damit später weitere Sprachen möglich sind.
- **Schriften:** SkiaSharp liest kein WOFF2. Die statischen TTF-Schnitte von Google Fonts liegen in `src/Tauchplaetze.Core/Features/Social/Fonts/` mit den Lizenzen (`OFL-*.txt`): `BricolageGrotesque-ExtraBold.ttf` (optische Grösse 72pt), `IBMPlexMono-Regular.ttf`, `IBMPlexSans-Regular.ttf`, `IBMPlexSans-SemiBold.ttf`. Ein Regeltest (`EmbeddedResourceTests`) verlangt sie. Fehlt eine Datei trotzdem zur Laufzeit, zeichnet der Job mit der Standardschrift und loggt eine Warnung.
- **Bildtext** (nur Feed, Stories haben keinen): Tag, Platz, See und Index pro Zeile, «Link im Profil» und wenige Hashtags (etwa `#tauchen #tauchenschweiz #scubadiving` und der See). Links sind im Bildtext nicht klickbar.

## Technik

- **Konto:** Instagram als Business- oder Creator-Konto. Marc legt es selbst an und verbindet es mit einer App im Meta-Entwicklerportal. Neue Apps bekommen nur noch die Instagram API mit Unified Login (Facebook Login for Business, Business-Portfolio, Konto als Instagram-Tester). Meta verlangt dabei auch den Zugriff auf Nachrichten. Der Code nutzt nur `instagram_content_publish`. Für das eigene Konto reicht der Zugang ohne Prüfung durch Meta.
- **Token:** Systemnutzer-Token im Key Vault (`Instagram--AccessToken`), läuft nie ab. Die Calls gehen an `graph.facebook.com` mit der ID des Kontos (`Instagram:AccountId`). Ohne Token, ohne ID oder mit `Instagram:Enabled = false` (lokal) postet die App nichts.
- **Ablauf:** Der Command `PublishInstagram` liest den besten Platz wie die Startseite (`GetBestSites`), zeichnet das Bild, legt es in Blob Storage (Container `social`, privat, `{datum}-story.jpg`; Instagram lädt es über `/social/{datei}` der Website) und veröffentlicht es über die Content Publishing API. Am Freitag folgt der Ausblick. Der `InstagramWorker` startet ihn täglich um 07:00 und 13:30, nach den Prognose-Läufen (Job `Instagram` auf der Plattform). Der Termin um 13:30 holt nach, was am Morgen scheiterte, auch den Ausblick am Freitag. In Admin › Jobs startet «Jetzt posten» denselben Lauf von Hand. Der Termin um 19:00 gehört dem Echolot (Story 010).
- **Bild:** JPEG, serverseitig gezeichnet (etwa mit SkiaSharp) mit den Schriften der App. Kein Browser auf dem Server.
- **Idempotenz:** Pro Tag höchstens eine Story, pro Woche höchstens ein Ausblick (unique `Date`, `Kind` in `SocialPosts`).
- **Flüsse:** ohne Querschnitt und ohne Sprungschicht. Durchmischte Seen zeigen «durchmischt», fehlende Daten «nicht bestimmt».
- **Nie doppelt** (Entscheid Marc, 04.12.2026): Der Job reserviert den Post in `SocialPosts`, bevor er sendet. Scheitert ein Schritt vor dem Veröffentlichen (Bild speichern, Container anlegen), gibt er die Reservierung frei, und der Termin um 13:30 holt den Post nach. Scheitert `media_publish` selbst, ist offen, ob der Post erschien. Die Reservierung bleibt, der Post fällt dann lieber aus. Kein Retry innerhalb eines Laufs. Die übrigen Posts des Laufs versucht der Job trotzdem. Ein Fehler blockiert nie die Prognose.
- **Grenzen der API:** einige Dutzend Posts pro Tag. Mit höchstens zwei Posts pro Tag kein Thema.
- **Kosten:** ein bis zwei Bilder pro Tag in Blob Storage (nach 14 Tagen gelöscht), pro Post rund drei Calls bei Instagram plus Abfragen des Status. Praktisch keine.
- **Datenquellen:** Die Werte stammen aus unserer Prognose. Wo eine Quelle eine Angabe verlangt (etwa Alplakes), gehört sie in den Bildtext.

## Specs

Nachgezogen: `specs/datastructure.md` (`SocialPosts`, `ChannelsAllowed`), `specs/infrastructure.md` (Container `social`, Secret, Job), `specs/cms.md` (Bestätigung beim Hochladen).

## Neuigkeit

Eintrag «tauchplaetze.ch auf Instagram» im Echolot mit dem Link im Fuss, der täglichen Story und dem Ausblick am Freitag (04.12.2026).
