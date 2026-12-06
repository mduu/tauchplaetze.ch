# Infrastruktur und Deployment

Ziel: Betrieb unter **CHF 20 pro Monat**. Region: **Switzerland North** (Entscheid Marc, 20.10.2026; Rückfall West Europe). Serverless und das Free Offer sind dort verfügbar (geprüft 20.10.2026 mit `az sql db list-editions`).

Bicep: `deploy/main.bicep` (Resource-Group-Scope, die Resource Group legt Marc von Hand an), Module in `deploy/modules/`, Werte in `deploy/main.bicepparam`. Schritte zum Go-live: `doc/go-live.md`.

## Azure-Ressourcen

| Ressource | Name (Vorschlag) | SKU | Bemerkung |
|---|---|---|---|
| Resource Group | `rg-tauchplaetze-prod` | – | |
| App Service Plan | `asp-tauchplaetze-prod` | Linux, Basic B1 | eine Instanz, «Always On» für den Worker |
| Web App | `app-tauchplaetze-prod` | .NET 10 | System-assigned Managed Identity |
| SQL Server (logisch) | `sql-tauchplaetze-prod` | – | nur Entra-Authentifizierung |
| SQL Database | `sqldb-tauchplaetze` | **Basic, 5 DTU, 2 GB** (Entscheid Marc, 20.10.2026); Free Offer als Option `sqlPlan = 'Free'` | siehe unten |
| Storage Account | `sttauchplaetzeprod` | Standard LRS | Container `media`, `forecast-raw`, `models`, `locks`, `terrain` |
| Log Analytics + Application Insights | `log-tauchplaetze-prod`, `appi-tauchplaetze-prod` | Pay-as-you-go | Tageslimit 0.15 GB (unter dem Gratisvolumen von 5 GB im Monat), 50 % Sampling der Traces (`Telemetry:SamplingRatio` = 0.5, Logs nie), Aufbewahrung 30 Tage, IP-Adressen nicht speichern (Standard von Application Insights, nicht ändern) |
| Key Vault | `kv-tauchplaetze-prod` | Standard, RBAC | Secrets der App, als Key-Vault-Referenzen in den App Settings |
| Action Group, Alerts, Budget | `ag-tauchplaetze-prod`, `alert-*`, `budget-tauchplaetze-prod` | – | nur mit `ALERT_EMAIL`, siehe «Betrieb» |
| Dashboard, Workbook | `dash-tauchplaetze-prod`, «tauchplaetze.ch – Betrieb und Nutzung» | – | kostenlos, siehe «Betrieb» |

Ausserhalb von Azure:

| Dienst | Zweck | Kosten |
|---|---|---|
| DNS bei Hostpoint | A-Record auf App Service, CNAME `www`, Mail (MX, SPF, DKIM, DMARC). Entscheid Marc, 21.10.2026: kein Cloudflare vorerst, Weiterleitungen in der App (`seo.md`), App Service Managed Certificates | bestehend |
| Cloudflare (Free), später | Proxy, CDN für Fotos, `restrictToCloudflare` (`doc/go-live.md`, 9b) | 0 |
| GitHub | Repository, Actions | 0 (privat, freies Kontingent) |
| Domains | bereits im Besitz von Marc | bestehend |

## Azure SQL Free Offer

Stand 21.10.2026: Prod nutzt **Basic** (5 DTU, 2 GB, ADR-003, Nachtrag). Der Abschnitt beschreibt die Option Free Offer (`sqlPlan = 'Free'`).

Quelle: Microsoft Learn, «Azure SQL Database free offer».

- Pro Datenbank und Monat: **100'000 vCore-Sekunden** Serverless-Compute, **32 GB** Daten, 32 GB Backup.
- Bis zu 10 Datenbanken pro Subscription. Gilt für die Lebensdauer der Subscription. Die Menge erneuert sich jeden Monat.
- Unabhängig vom Subscription-Typ. Ausgeschlossen ist nur «Azure for Students Starter».
- Erstellen: Azure SQL Hub (`aka.ms/azuresqlhub`) → «Create a database» → **«Start free»**. Das Banner «Free offer applied!» muss erscheinen. Die Kostenschätzung muss null zeigen.
- **Region:** Die erste Gratis-Datenbank legt die Region für alle weiteren Gratis-Datenbanken der Subscription fest. Darum gleich `Switzerland North` wählen.
- **Verhalten am Limit** (Einstellung «Behavior when free limit reached»):
  - «Auto-pause the database until next month»: Datenbank pausiert bis Monatsende. Point-in-time Restore 7 Tage, nur LRS-Backup.
  - «Continue using database for additional charges»: läuft weiter, Mehrverbrauch zu normalen Serverless-Preisen. **Nicht umkehrbar.**
- **Start:** Auto-Pause-Variante. Alert auf die Metrik «Free amount remaining» bei unter 10'000 vCore-Sekunden. Zeigt der Verbrauch, dass das Limit eng wird: auf «Continue» umstellen.
- Der Output Cache und die tägliche Vorberechnung würden den Verbrauch tief halten. Nach einer Pause dauert die erste Anfrage spürbar länger. Der Cache überbrückt das.
- Offene Datenbankverbindungen (z.B. ein offenes Query-Tool) verhindern Auto-Pause. Nach der Arbeit trennen.
- Ob das Angebot GA oder Preview ist, steht nicht auf der Seite. In der FAQ prüfen.

## Blob Storage

| Container | Inhalt | Zugriff |
|---|---|---|
| `media` | Bildgrössen als WebP ohne Metadaten (ADR-009), `Cache-Control: immutable` | öffentlich lesbar. Cloudflare davor ist ein späterer Ausbau (Entscheid 17.10.2026: einfacher und günstiger als ein Endpunkt der App; DNS vorerst bei Hostpoint, 21.10.2026) |
| `media-pending` | Hochgeladene Fotos bis zur Freigabe, dazu immer das Original (mit EXIF) | privat |
| `social` | Bilder für Instagram (`{datum}-story.jpg`, `{datum}-weekend.jpg`, `{datum}-echolot.jpg`). Instagram lädt sie über die URL. Der Job löscht sie nach 14 Tagen. Dazu die Screenshots neuer Funktionen aus der CI (`news/{id}.png`, Story 010), die bleiben. In Prod legt das Deployment den Container an (`storage.bicep`), lokal der Core | öffentlich lesbar |
| `revisions` | Inhalt aller Versionen der Plätze als JSON (`{diveSiteId}/{number}.json`) | privat |
| `forecast-raw` | Rohdaten der Läufe als JSON | privat |
| `models` | ML-Modelle (Phase 2) | privat |
| `terrain` | Höhenraster der 3D-Ansicht (`{e}_{n}-{hash}.bin`, rund 314 KB pro Platz, zusammen rund 80 MB). Die App liefert sie unter `/3d/{datei}` aus. Der Core legt den Container selbst an | privat |
| `locks` | Blob Leases für Job-Sperren | privat |

## Storage Queues

| Queue | Inhalt |
|---|---|
| `mail-jobs` | Mails, die auf den Versand warten (ADR-010) |
| `mail-jobs-deadletter` | Mails nach fünf Fehlversuchen oder einem nicht behebbaren Fehler, Ablauf nach 30 Tagen (`Mail:DeadLetterRetentionDays`, Datenschutz) |

- Im bestehenden Storage Account. Lokal legt Aspire die Ressource `queues` an (Azurite), die Queues entstehen beim ersten Zugriff.
- Kosten: Der Worker pollt alle 5 s, bei leerer Queue bis alle 30 s. Höchstens rund 520 000 Receive-Aufrufe pro Monat, das sind etwa 20 Rappen (Storage-Transaktionen um CHF 0.0004 pro 10 000).
- **Prod-Konfiguration:** Connection `queues` auf den Queue-Endpoint des Storage Accounts (`https://{account}.queue.core.windows.net`), Zugriff über Managed Identity der App mit der Rolle «Storage Queue Data Contributor». Kein Schlüssel in der Konfiguration.
- **SMTP:** `Mail:TimeoutSeconds` (Standard 20). Die Queue verarbeitet 4 Mails pro Durchgang mit 5 Minuten Sichtbarkeit (ADR-010).
- **Health-Check:** `/health/ready` prüft die Queue noch nicht.
- **Alert vor dem Go-Live:** Log-Suche auf «moved to deadletter» und «awaiting investigation» (Application Insights), Benachrichtigung an Marc.

Lifecycle-Regel: `forecast-raw` nach 90 Tagen in die Cool-Stufe. `revisions` bleibt in der Hot-Stufe (kleine Dateien, selten gelesen, aber die History soll schnell laden).

## Neue Ressource oder neues Secret

Checkliste für jede Änderung, die eine Azure-Ressource, einen Container oder ein Secret braucht:

1. **Container mit öffentlichem Zugriff** legt in Prod `deploy/modules/storage.bicep` an, nicht der Core (lokal mit Azurite darf er es). Die App hat nur «Storage Blob Data Contributor» und darf den öffentlichen Zugriff nicht setzen. Private Container darf der Core selbst anlegen.
2. **Feature mit externem Konto** (Token, Key) bekommt einen Parameter in `main.bicep`, Standard `false`. Die Key-Vault-Referenz und der Schalter entstehen erst mit `true`. Ohne Secret startet die App nicht (`KeyVaultReferences`).
3. **Werte, die ein Job erneuert und in der Datenbank speichert**, hängen an den Data-Protection-Schlüsseln. Die Spec nennt, wie man sie nach einem Verlust ersetzt.
4. **Migration, die Daten für Rechte oder Zustimmung setzt**, nennt die Regel im Kommentar der Migration und in der Spec. Sie ist eher zu streng als zu locker.
5. **Spec im selben Change:** Container in «Blob Storage», Secret in «IaC», Schalter und Kosten in «Umgebungen».

## Kosten (Listenpreise Switzerland North in CHF, Azure Retail Prices API, 20.10.2026)

| Posten | Preis | ca. pro Monat |
|---|---|---|
| App Service B1 Linux | 0.0165 pro Stunde | CHF 12.05 |
| Azure SQL Free Offer | 0 bis zum Kontingent | CHF 0 |
| oder Azure SQL Basic (5 DTU) | 0.1474 pro Tag | CHF 4.50 |
| Serverless über dem Kontingent (nur mit «Continue») | 0.5253 pro vCore-Stunde | bei dauernd 0.5 vCore rund CHF 190 |
| Blob Storage (einige GB), Storage Queues, Key Vault | | unter CHF 1 |
| Log Analytics mit Tageslimit 0.15 GB | im Gratisvolumen | CHF 0 |
| Alerts (2–3 Metrik-Alerts, 3 Log-Alerts stündlich) | | CHF 0.50–2 |
| Cloudflare, GitHub | | CHF 0 |
| **Total mit Basic (Standard)** | | **ca. CHF 18–20** |
| Total mit Free Offer | | ca. CHF 13–15 |

**Risiko Free Offer (20.10.2026):** 100 000 vCore-Sekunden sind bei 0.5 vCore rund 55 Stunden online im Monat. Jeder Zugriff hält die Datenbank mindestens 15 Minuten wach (`autoPauseDelay`). Der Abfluss-Job schreibt alle 30 Minuten, dazu kommen Besucher und Prognose-Läufe. Die Datenbank wäre so fast immer online, das Kontingent nach wenigen Tagen aufgebraucht. Mit «Auto-pause» ist die Datenbank dann bis Monatsende nicht erreichbar. Darum Basic als Standard (Entscheid Marc, 20.10.2026).

Nicht verwenden: Azure Front Door (allein teurer als das ganze Budget), Cosmos DB (unnötig), Premium-SKUs.

## Umgebungen

- **Lokal:** Aspire (`Tauchplaetze.AppHost`) startet SQL Server und Azurite im Container. Beide behalten ihre Daten in einem Volume. Die Web-App migriert die Datenbank beim Start und legt fehlende Stammdaten an (`Database__PrepareOnStartup`).
- **Admins lokal:** `Accounts:Admins` als User Secret der Web-App, z.B. `dotnet user-secrets set "Accounts:Admins:0:Email" "…"` und `…:0:DisplayName`. Ohne Admin legt der Start keine Plätze an.
- **Speicher für Docker:** SQL Server braucht rund 2 GB im Container. Laufen SQL Server anderer Projekte, stirbt der Container mit Fehler 17138 (17.10.2026). Dann andere SQL-Container stoppen oder Docker mehr Speicher geben.
- **Bild-URLs:** `Media:PublicBaseUri`, die Adresse vor dem Container `media` (später Cloudflare, heute leer). Ohne Wert gilt die Adresse des Containers, lokal Azurite.
- **Container für Fotos:** Lokal legt der Core `media-pending` und `media` einmal pro Prozess an, `media` mit öffentlichem Lesezugriff auf Blobs. In Prod legt das Deployment `media` an: Storage Account mit `AllowBlobPublicAccess = true`, Container mit Zugriff «Blob». Ohne diese Einstellung scheitert die Freigabe von Fotos.
- **Fotos, Kosten und Missbrauch:** Ein Foto belegt das Original (bis 25 MB, privat) und vier WebP-Grössen (zusammen etwa 1 MB). 1000 Fotos sind rund 5–25 GB, auf Standard LRS etwa CHF 0.10–0.50 im Monat. Grenzen gegen Missbrauch: 30 Uploads pro Stunde und 100 pro Tag und Konto, 25 MB und 50 Megapixel pro Datei, ein Bild gleichzeitig in Bearbeitung. Öffentlich wird ein Foto erst mit der Freigabe einer Version durch die Moderation. Private, nie verwendete Fotos bleiben vorerst liegen.
- **Betreiber für Impressum und Kontakt:** `Operator:Name` und `Operator:Address` (Zeilen mit `\n`) stehen im Impressum. `Operator:Email` ist nur der Empfänger des Kontaktformulars und erscheint nie auf der Website. Name und Adresse stehen in `appsettings.json` (Stand 18.10.2026: Marc Dürst, Privatperson). Die E-Mail steht nie in einer Datei im Repository: lokal als User Secret der Web-App, in Prod als App Setting bzw. Secret der App (`Operator__Email`). Fehlt eine Angabe, zeigt das Impressum «Angaben folgen» bzw. das Formular einen Fehler, und der Start schreibt eine Warnung ins Log. Vor dem Go-Live vollständig.
- **Rate Limit Seiten:** Gegen Scraper, die die Datenbank vollaufen lassen. Pro Client und ohne Anmeldung ein Token Bucket: `Pages:RateLimit:Burst` (Standard 120) Seiten auf einmal, danach `Pages:RateLimit:PerMinute` (Standard 60) pro Minute. Ein Mensch erreicht das nicht, auch nicht mit vielen Tabs. Dazu über alle Clients höchstens `Pages:RateLimit:Concurrent` (Standard 4) Seiten gleichzeitig, weitere warten in einer Queue (`QueueLimit` 200). Abgewiesen: 429 mit `Retry-After: 60`, Googlebot drosselt dann. Zählt nur Seiten (Razor Components), die nicht aus dem Output Cache kommen, keine statischen Dateien, Health Checks oder Endpoints. Client wie beim Kontaktformular. Die 429 zeigt keine Status-Code-Seite.
- **Rate Limit Meldungen:** «Tauchgang melden» höchstens `Reports:RateLimit:PerHour` (Standard 20) POST pro Stunde und Client, zusätzlich zur Grenze von 10 Meldungen pro Konto und Tag im Core. Abgewiesen leitet auf dieselbe Seite mit `limit=1`.
- **Rate Limit Konto-Formulare:** Anmeldung höchstens `Accounts:RateLimit:SignInPerHour` (Standard 20), Registrierung, «Passwort vergessen» und «Neues Passwort» zusammen `Accounts:RateLimit:FormsPerHour` (Standard 10) pro Stunde und Client. Nur POST zählt. Abgewiesen leitet auf dieselbe Seite mit `limit=1` und einem Hinweis. Zählt im Arbeitsspeicher, Client wie beim Kontaktformular.
- **Rate Limit Kontaktformular:** `Contact:MessagesPerHour` (Standard 5) pro Stunde und Client, nur im Arbeitsspeicher der App (bei mehreren Instanzen pro Instanz), IPv6 auf das /64-Netz gekürzt. `CF-Connecting-IP` zählt nur mit `Contact:TrustCloudflareHeader = true`. In Prod setzt `restrictToCloudflare` (Bicep) beides zusammen: Access Restrictions auf die IP-Bereiche von Cloudflare (Default Deny, SCM-Site offen) und den Schalter. Ohne Beschränkung könnte jede Anfrage den Header fälschen. Die Data-Protection-Schlüssel für die Zeitfalle bestehen in Prod über Neustarts, weil App Service sie unter `$HOME` ablegt (siehe «Data Protection»).
- **Sperrliste Kontaktformular:** Secret `Contact--BlockedDomains` im Key Vault (Einstellung `Contact:BlockedDomains`), Domains getrennt mit Komma oder Leerzeichen. Liegt die Adresse der Absenderin in einer dieser Domains (auch Subdomain) oder nennt die Nachricht eine, verwirft der Core sie still: Das Formular zeigt «gesendet», es geht keine Mail hinaus, das Log schreibt `Contact message dropped: blocked domain` ohne Adresse. Die Liste steht nur im Key Vault, nie im Repository: Das Repository ist öffentlich, und es nennt keine konkreten Websites. Ein App Setting von Hand würde der nächste Lauf von `infra.yml` löschen, darum die Key-Vault-Referenz. Ein Eintrag, der keine Domain ist (auch eine ungelöste Referenz), sperrt nichts. Nach einer Änderung des Secrets die Referenzen neu laden (`…/config/configreferences/appsettings/refresh`), ein normaler Neustart reicht nicht (Erfahrung vom 23.11.2026 mit `Operator--Email`). Ablauf: Skill `contact-blocklist`.
- **Links in Mails:** `PublicSite:BaseUri` (Standard `https://tauchplaetze.ch`). Lokal setzt Aspire die Adresse der Web-App. Die Links kommen nie aus dem Host-Header der Anfrage (Entscheid Marc, 18.10.2026).
- **Inhalt von Prod nach lokal (ADR-011):** In Prod das Secret `Content--ExportKey` im Key Vault (lang, zufällig, z.B. `openssl rand -base64 32`). Ohne Wert ist `/api/platform/content-export` aus (404). Lokal setzt Aspire `Content__ImportEnabled=true`. Für den Abruf als User Secrets der Web-App: `dotnet user-secrets set "Content:SourceBaseUri" "https://tauchplaetze.ch/"` und `dotnet user-secrets set "Content:ExportKey" "…"` (derselbe Wert wie in Prod). Ablauf: in Prod erfassen, lokal auf `/platform/inhalt` «Aus Prod übernehmen». In Prod `Content:ImportEnabled` nie setzen. Der Abruf geht nur über HTTPS. Das Rate Limit des Endpoints (10 pro Stunde) zählt den Client wie das Kontaktformular.
- **Automatisch übersetzen (`cms.md`):** In Prod das Secret `Translation--ApiKey` im Key Vault: ein Schlüssel der Claude API aus einem eigenen Workspace mit Spend-Limit (z.B. 10 USD pro Monat). Lokal optional als User Secret der Web-App (`Translation:ApiKey`). Ohne Wert fehlt der Button. Das Secret vor dem nächsten Infra-Deploy setzen, sonst startet die App nicht.
- **IndexNow:** In Prod das Secret `IndexNow--Key` im Key Vault (`openssl rand -hex 16`, öffentlich, aber nicht im Repo), `IndexNow__Enabled=true` im Bicep. Lokal aus. Externer Aufruf: `POST https://api.indexnow.org/indexnow`, höchstens alle 10 Minuten und nur nach Änderungen an Inhalten (`seo.md`, «IndexNow»).
- **Instagram:** Parameter `instagramEnabled` in `main.bicep`, Standard `false`. Erst auf `true`, wenn das Secret `Instagram--AccessToken` im Key Vault liegt (Systemnutzer-Token aus dem Meta-Entwicklerportal, Instagram API mit Unified Login, läuft nie ab). Die ID des Kontos steht in `appsettings.json` (`Instagram:AccountId`). Dann setzt das Bicep die Key-Vault-Referenz und `Instagram__Enabled=true`. Lokal aus. Der Job `Instagram` läuft täglich um 07:00 und 13:30 (Nachholen) nach den Prognose-Läufen und um 19:00 für das Echolot (Story 010). Externe Aufrufe: höchstens drei Posts pro Tag (Story, am Freitag der Ausblick, am Abend ein Echolot-Post), je rund drei Calls an `graph.facebook.com` plus die Abfragen des Status. Der Termin um 13:30 holt nur Posts nach, die vor dem Veröffentlichen scheiterten. Einen Post, dessen Veröffentlichen begann, sendet er nie ein zweites Mal. Kosten: keine.
- **Neuer Token für Instagram** (etwa nach einem Leck): im Meta-Entwicklerportal unter «API setup with Unified login» einen neuen Token erzeugen, das Secret im Key Vault ersetzen und die Web App neu starten.
- **BAFU-Abflussvorhersage:** In Prod die Secrets `Hydro--Forecast--Username` und `Hydro--Forecast--Password` im Key Vault, lokal als User Secrets der Web-App (`Hydro:Forecast:Username`, `Hydro:Forecast:Password`), in einem eigenen Terminal gesetzt, nie im Chat. Ohne Werte holt der Abfluss-Job keine Vorhersage. `Hydro__Forecast__BaseUrl` nur über HTTPS.
- **Rauchtest:** Nach jedem App- und Infra-Deploy prüft `.github/scripts/smoke.sh` Inhalte, nicht nur HTTP 200: `robots.txt`, `sitemap.xml`, `llms.txt`, das Impressum auf `/de/ueber` mit `<address>` und ohne `data-operator-missing`, eine Platzseite aus der Sitemap mit Titel, Canonical und JSON-LD. Fehlt etwas, wird der Lauf rot (24.10.2026). Das Skript nennt keine Personendaten.
- **Kein älterer Commit über einen neueren:** Nach zwei Merges kurz nacheinander können die Tests des älteren Commits später fertig sein. `deploy.yml` liest darum zuerst `X-Build` von `/alive`. Ist der eigene Commit ein Vorfahre der laufenden Version, überspringt der Lauf den Deploy. Ein manueller Lauf deployt immer (Rollback). Anlass: Am 23.11.2026 überschrieb der ältere von zwei Commits den neueren.
- **Deploy wartet auf den Prognose-Lauf:** Vor dem Deploy warten `deploy.yml` und `infra.yml`, solange `/health/run` `running` meldet, höchstens 45 Minuten. Ein Neustart bräche den Lauf sonst ab (24.10.2026). Nach 45 Minuten geht der Deploy mit einer Warnung weiter; der Worker holt einen abgebrochenen Lauf beim Start nach (`forecast.md`, «Abbruch und Nachholen»).
- **Neustart nach dem Infra-Deploy:** `infra.yml` startet die App nach dem Bicep-Deploy gezielt neu, wartet auf `/alive` und macht den Rauchtest. Anlass: Nach dem Infra-Deploy vom 24.10.2026 zeigten Impressum und eine Platzseite rund 15 Minuten unvollständige Inhalte, bis der nächste Neustart sie behob.
- **HEAD:** Öffentliche Seiten beantworten `HEAD` wie `GET`, ohne Body (`HeadRequests`, 24.10.2026). Razor-Komponenten kennen nur GET und POST und gaben 405. Link-Prüfer, manche Crawler und `curl -I` nutzen HEAD. Die Middleware steht vor `UseRouting`.
- **Run from Package:** `WEBSITE_RUN_FROM_PACKAGE=1`. App Service startet die App aus dem ZIP des Deploys, `wwwroot` ist schreibgeschützt. Ohne das überschrieb der Deploy die DLLs der laufenden App, und `/de` lieferte rund 2 Minuten lang 500 (`Invalid assembly public key`, 21.10.2026). Die App schreibt nichts nach `wwwroot`. Die Data Protection Keys liegen unter `$HOME/ASP.NET`. Der Deploy meldet Erfolg, bevor die neue Version läuft (am 21.10.2026 rund 2½ Minuten später). Darum nennt `/alive` den Commit im Header `X-Build` (`SourceRevisionId` beim Publish), und `deploy.yml` wartet bis zu 10 Minuten, bis der neue Commit antwortet. Kommt er nicht, ist der Lauf rot («Neue Version läuft nicht»).
- **Geduld beim Start:** Beim Deploy startet App Service den Container der Managed Identity neu («StartingMsiContainer», 12–55 s), der die Tokens ausgibt. Die Identity selbst bleibt. Einige Minuten lang scheitert dann die Anmeldung bei der Datenbank, für die alte und die neue Instanz (Deploy vom 27.11.2026: gut 4 Minuten, «Connection reset by peer» beim Login). Die Vorbereitung der Datenbank beim Start versucht es darum bis 8 Minuten lang alle 20 s neu, unter der Startfrist von 10 Minuten (`WEBSITES_CONTAINER_START_TIME_LIMIT`). Vorher stürzte die App nach knapp 4 Minuten ab, und App Service startete alles ein zweites Mal: Das Deploy dauerte so rund 15 statt 4 Minuten.
  - **Hauptursache eines langsamen Starts ist die CPU** (Analyse vom 28.11.2026): Am 27.11. lag der B1-Server während der Starts bei 93–100 % CPU, schon vorher war er ungewöhnlich ausgelastet (Mittel 29 % statt 5–12 %, Speicher 84–89 %). Die App brauchte vom Container bis «Now listening» 3½ Minuten. Derselbe Build startete auf einem ruhigen Server in 49 s. Die Datenbank (Basic, ohne Auto-Pause) war beim Start fast ohne Last. Feste Schritte von App Service vor der App: Netz, Container der Managed Identity und Container zusammen 1–1½ Minuten.
  - **ReadyToRun** (`deploy.yml`, `--runtime linux-x64 -p:PublishReadyToRun=true`): Der Code wird beim Publish kompiliert, nicht beim Start. Mit der festen Runtime enthält das Paket nur die nativen Bibliotheken für Linux x64: 201 statt 626 MB.
  - **Worker warten** nach dem Start 2 Minuten (`Jobs:StartupGrace`, lokal mit Aspire 0), bevor Prognose, Abfluss und Seepegel laufen. So gehört die CPU zuerst dem Warmup von `/de`. Fällt ein geplanter Prognose-Lauf in die Pause, startet er gleich danach.
  - **Messung:** Die App schreibt die Dauer jeder Startphase ins Log (Kategorie `Tauchplaetze.Startup`: `HostBuilt`, Schritte der Vorbereitung, `DatabasePrepared`, `Ready`, je mit Sekunden seit Start des Prozesses; die Schritte auch bei einem Fehlschlag, mit `succeeded False`). App Insights erhält vor «Now listening» oft nichts. Die Zeilen stehen darum auch in `AppServiceConsoleLogs`, mit `AppServicePlatformLogs` per Diagnose-Einstellung im Workspace (`webApp.bicep`). Die Konsole schreibt in Prod nur Warnungen und diese Zeilen (`appsettings.Production.json`). Abfrage: `AppServiceConsoleLogs | where ResultDescription has "Startup" | project TimeGenerated, ResultDescription`.
  - **Nicht umgesetzt:** Migrationen nur bei ausstehender Migration anwenden. Der Gewinn ist ungemessen, und `MigrateAsync` prüft dabei auch offene Modelländerungen. Erst wieder ansehen, wenn die Messung zeigt, dass `Migrate` viel Zeit braucht. Ein grösserer Plan (B2) sprengt das Budget.
- **Forwarded Headers:** `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true`. Die App übernimmt Client-IP und Schema aus `X-Forwarded-For` und `X-Forwarded-Proto` des Frontends von App Service (nur den letzten Eintrag, den das Frontend selbst setzt). Ohne die Einstellung sah die App die interne IP des Frontends und `http` (23.10.2026): Alle Besucher teilten sich die Rate Limits, und die Logs zeigten `http://`-URLs.
- **Warm-up:** `WEBSITE_WARMUP_PATH=/de`. Nach einem Start fragt App Service zuerst die Startseite ab, so trifft der Kaltstart keinen Besucher. In den ersten 5 Minuten nach einem Start lag P95 sonst bei 2.2 s statt 0.8 s (22.10.2026).
- **Startzeit:** `WEBSITES_CONTAINER_START_TIME_LIMIT=600`. Der erste Start migriert die leere Datenbank und legt die Stammdaten an, das dauerte am 20.10.2026 länger als die Standardgrenze von 230 s. Danach startet die App in rund 90 s. `Azure.Identity` loggt erst ab Warning.
- **PROD:** einzige Cloud-Umgebung (wie feldnah). Keine Test-Umgebung in Azure. Ein Health Check nach dem Deploy ist das Sicherheitsnetz.

## IaC

- Azure Bicep in `/deploy` (wie feldnah), **Resource-Group-Scope**. Infra-Deploy manuell über `infra.yml` (`workflow_dispatch`): Standard what-if (Environment `prod-app`; volles Ergebnis, zusammengefasst von `.github/scripts/whatif-summary.py`: nur echte Änderungen mit vorher/nachher, Rauschen von Azure ausgeklappt, Geheimnisse maskiert, 31.10.2026), Deploy erst nach Freigabe durch den Required Reviewer (Marc) im Environment `prod`.
- **Environments in GitHub** (Entscheid Marc, 20.10.2026): `prod-app` ohne Freigabe für den App-Deploy und das what-if, `prod` mit Marc als Required Reviewer für den Infra-Deploy. Beide nur vom Branch `main`. OIDC mit je einer Federated Credential pro Environment, keine für den Branch.
- **Key Vault mit Purge Protection:** Gelöschte Secrets lassen sich 90 Tage nicht endgültig löschen und bleiben wiederherstellbar. Kostet nichts. Nicht umkehrbar: Der Key Vault lässt sich danach nicht mehr ohne diese Frist entfernen.
- **Von Hand, nicht im Template** (Entscheid Marc, 20.10.2026): die Resource Group, die Rollen der Managed Identity und der SQL-Benutzer der App (`doc/go-live.md`). Der GitHub-Service-Principal hat nur Contributor auf der Resource Group und vergibt keine Rechte. Dazu «Storage Blob Data Contributor» nur auf dem Container `social` für die Screenshots (Story 010).
- Persönliche Werte (Object ID des SQL-Admins, Adresse für Alerts) kommen aus Umgebungsvariablen (`readEnvironmentVariable` in `main.bicepparam`), in GitHub aus Secrets (Logs eines öffentlichen Repositorys sind öffentlich, Variablen sind nicht maskiert). Vor dem ersten Infra-Deploy überspringt `deploy.yml` Deploy und Health, weil die Web App fehlt.
- **Keine Secrets im Template.** Bicep legt keine Key-Vault-Secrets an, ein Deploy würde sonst gesetzte Werte überschreiben. Marc setzt sie einmal.
- **Zugriff nur über Entra:** SQL nur mit Entra-Anmeldung, Storage ohne Schlüssel (`allowSharedKeyAccess: false`), Deploy ohne Basic-Auth für FTP und SCM. Rollen der Managed Identity: «Storage Blob Data Contributor» und «Storage Queue Data Contributor» auf dem Storage Account, «Key Vault Secrets User» auf dem Key Vault. SQL-Benutzer per SQL mit `db_owner`, weil die App migriert.
- **App Settings (prod):** Connection Strings `tauchplaetze` (`Authentication=Active Directory Default`, Timeout 90 s), `blobs` und `queues` als Endpoint-Adresse (Aspire nimmt dann die Managed Identity). `APPLICATIONINSIGHTS_CONNECTION_STRING`. `Database__PrepareOnStartup=true`. Mail-Host, Port und TLS (ADR-012).
- **Secrets als Key-Vault-Referenzen** (`@Microsoft.KeyVault(VaultName=kv-tauchplaetze-prod;SecretName=…)`, `keyVaultReferenceIdentity: SystemAssigned`): `Accounts--Admins--0--Email`, `Operator--Email`, `Contact--BlockedDomains`, `Mail--UserName`, `Mail--Password`, `Hydro--Forecast--Username`, `Hydro--Forecast--Password`, `Content--ExportKey`, `Translation--ApiKey`, `IndexNow--Key`, mit `instagramEnabled` auch `Instagram--AccessToken`. App Service löst sie auf. Fehlt ein Secret oder die Rolle, bleibt der Text stehen: Der Start bricht dann ab und nennt nur den Key (`KeyVaultReferences`).
- **Data Protection ohne eigene Konfiguration** (wie feldnah, Entscheid Marc, 20.10.2026): App Service legt die Schlüssel automatisch unter `$HOME/ASP.NET/DataProtection-Keys` ab. Vertretbar, weil es eine Instanz gibt. Die Schlüssel liegen unverschlüsselt im Dateispeicher der App. Wird die Web App neu angelegt, sind sie weg: Anmeldungen und Links in offenen Mails werden dann ungültig (offener Punkt #29 erledigt).
- **Budget** auf der Resource Group (`deploy/modules/budget.bicep`).
- **Entra-Anmeldung an SQL:** Ab SqlClient 7 braucht sie das Paket `Microsoft.Data.SqlClient.Extensions.Azure` (im Core referenziert).

## CI/CD (GitHub Actions)

| Workflow | Auslöser | Schritte |
|---|---|---|
| `ci.yml` | jeder Pull Request; für `main` aufgerufen von `deploy.yml` (`workflow_call`) | Restore, Build (`TreatWarningsAsErrors`), Tests (inkl. Testcontainers), Prüfung der `.resx`-Vollständigkeit |
| `deploy.yml` | Push auf `main` (nicht bei reiner Doku: `specs/`, `doc/`, `.claude/`, `README.md`, `AGENTS.md`, `CLAUDE.md`; Ausnahme `specs/ubiquitous-language.md`, das Glossar ist in den Core eingebettet), manuell | Job `ci` (ruft `ci.yml`: Build und Tests), danach Job `deploy`: Publish, Deploy auf App Service (OIDC, Environment `prod-app` ohne Freigabe), Prüfung von `/alive` und `/de`, Rauchtest, danach Screenshots neuer Funktionen für Instagram (`news-screenshots.sh`, Story 010: Playwright aus `.github/scripts/screenshots` mit Lockfile, `npm ci --ignore-scripts`, höchstens 10 Minuten, nur für Einträge ohne Bild, bricht den Deploy nie ab; braucht «Storage Blob Data Contributor» des GitHub-Service-Principals auf dem Container `social`). Ein Lauf pro Merge; bis 01.12.2026 liefen CI und Deploy als zwei Workflows nacheinander (Entscheid Marc, 01.12.2026). Ein manueller Lauf deployt ohne Tests (Rollback). Läuft erst, wenn `AZURE_CLIENT_ID` gesetzt ist. Actions sind auf Commit-SHAs gepinnt. |
| `infra.yml` | manuell | what-if (Zusammenfassung im Job), Deploy nach Freigabe |

- Anmeldung bei Azure über OpenID Connect (Federated Credential für `main` und das Environment `prod`). Keine Secrets im Repository.
- **SQL-Firewall «Azure-Dienste» (0.0.0.0), bewusst offen** (Security-Review 20.10.2026): Die Regel lässt alle Azure-Dienste zum SQL Server, nicht nur unsere App. Die Anmeldung geht nur über Entra (keine Passwörter), das hält Angriffe fern. Eine Regel auf die Outbound-IPs der App wäre enger, doch diese ändern sich bei einem Wechsel des Plans, und ein vergessener Nachtrag nimmt die Website offline. Ohne Auditing und Defender (Kosten).
- **Blob Soft Delete 14 Tage** für Blobs und Container. Ein Fehlgriff oder ein falscher Deploy löscht sonst Revisionen und Fotos endgültig.
- **EF-Migrationen beim Start der App** (Entscheid 20.10.2026, statt Bundle im Workflow): Der Start legt ohnehin Gewässer, Admins und Plätze aus dem Seed an (`Database:PrepareOnStartup`). Es gibt eine Instanz. Der Runner von GitHub braucht so keinen Zugang durch die Firewall von SQL. Scheitert eine Migration, startet die App nicht, und der Health Check im Workflow wird rot. Migrationen fügen nur hinzu (Review-Regel), eine ältere App läuft auf dem neueren Schema.

- **Updates der Abhängigkeiten** (Entscheid Marc, 06.12.2026): Dependabot (`.github/dependabot.yml`) prüft am 1. jedes Monats um 19:00 NuGet (`src/Directory.Packages.props`), npm (`.github/scripts/screenshots`) und die Actions (Commit-SHAs). Pro Ökosystem ein gebündelter Pull Request (`chore(deps)`), Marc merged von Hand. Sicherheitsupdates kommen sofort. Dependabot kann keinen «ersten Freitag im Monat»: Cron kombiniert Tag des Monats und Wochentag mit «oder».

## Betrieb

- Health Checks: `/alive` und `/health` prüfen nur die App, **ohne Datenbank**. App Service fragt `/alive` jede Minute ab, eine Abfrage der Datenbank jede Minute wäre unnötige Last (und mit der Option Free liesse sie Serverless nie pausieren). `/health/ready` prüft zusätzlich die Datenbank und einen brauchbaren Prognose-Lauf jünger als 30 h (`GetReadiness`). Der Endpoint ist öffentlich. Das Ergebnis gilt 30 s, so fragen viele Aufrufe die Datenbank höchstens zweimal pro Minute.
- Alerts (`deploy/modules/alerts.bicep`, an `ALERT_EMAIL`): Health Check von App Service unter 100 %; Prognose-Lauf gescheitert; seit 30 h kein brauchbarer Lauf; Mail in der Dead-Letter-Queue (ADR-010); Tageslimit der Logs erreicht (`_LogOperation`); Free-Offer-Kontingent unter 10 000 vCore-Sekunden (nur mit `sqlPlan = 'Free'`). Die Log-Alerts suchen die Texte der Logs aus `ForecastWorker` und `ProcessMailQueue` in `AppTraces` und prüfen stündlich. Ein Log mit Exception landet in `AppExceptions`, der Text dort nur in `Properties.OriginalFormat`; der Alert «Prognose-Lauf gescheitert» sucht darum in beiden Tabellen. Budget der Resource Group (Standard 25 im Monat): Mail bei 80 % und bei 100 % der Prognose.
- Telemetrie (`Tauchplaetze.ServiceDefaults`): Requests, Exceptions, Logs ab `Information` und ausgehende Aufrufe (Dependencies) gehen an Application Insights, nur mit `APPLICATIONINSIGHTS_CONNECTION_STRING`. Health Checks, statische Dateien (`/_framework`, `/_content`, `/bathymetry`, CSS, JS, Fonts, Bilder) und `/_blazor` erzeugen keinen Trace. Sampling: 50 % der Traces (`Telemetry:SamplingRatio` = 0.5 in `appsettings.json`, Entscheid Marc 01.12.2026). Logs werden nie gesampelt (`EnableTraceBasedLogsSampler` aus, siehe unten). Workbook und Dashboard rechnen mit `sum(ItemCount)`, die Zahlen bleiben statistisch korrekt. Grund: Die SQL-Spans der Seitenaufrufe (rund 22 je Seite) waren am 01.12.2026 rund 18 von 41 MB pro Tag. Vom 23.10. bis 01.12.2026 lief kein Sampling (Entscheid Marc 23.10.2026). Bis dahin galt höchstens 1 Trace pro Sekunde (`TracesPerSecond`). Das Sampling nach Traces verwarf dabei auch die Logs eines nicht gewählten Vorgangs (`EnableTraceBasedLogsSampler`, Standard an): Die Zeile `Forecast run …` kam nie an, und der Alert `alert-forecast-missing` löste fälschlich aus. Neu ist `EnableTraceBasedLogsSampler` aus, und die Zeile schreibt der Core am Ende jedes Laufs ohne Trace-Kontext. Das Volumen bleibt klein (ein Lauf rund 1–2 MB Dependencies), das Tageslimit von 0.15 GB greift weiterhin. Die Werte der Query-Parameter ersetzt OpenTelemetry durch `Redacted`. Seitenaufrufe zählen wir auf dem Server, kein Skript im Browser. Die Metriken der Instrumentierung (ASP.NET Core, HttpClient, Runtime) gehen nicht hinaus. Bis 01.12.2026 blieben vier davon (Dauer der Requests und der ausgehenden Aufrufe, Heap, GC-Pausen), rund 10 MB pro Tag. Sie dienten nur der Fehlersuche, die Dauer steht schon in Requests und Dependencies (Entscheid Marc, 01.12.2026). Die Standard-Metriken von Azure Monitor bleiben. Spans der Storage-Clients (Mail-Queue, Blobs, Lease) mit ihren HTTP-Aufrufen gehen nicht hinaus. Keine Ansicht liest sie, zusammen waren es am 23.10.2026 rund 90 von 135 MB pro Tag. Unter dem Request eines Bots (User-Agent enthält «bot», «crawl», «spider» oder «slurp») gehen keine Spans hinaus (`WithoutBotSubSpans`), der Request selbst schon: Dashboard und Workbook zählen die Bots weiterhin, «SQL-Last nach Herkunft» zeigt ihre DB-Last aber nicht mehr. SQL-Spans gehen ohne Statement-Text hinaus (`WithoutSqlText`), der Name kommt aus `db.query.summary`. Spans der Blazor-Verbindung im Admin-Bereich (Hub-Aufrufe über SignalR, UI-Events wie `oninput`) gehen samt allem darunter nicht hinaus (`WithoutCircuitSpans`). Das Workbook blendete sie schon aus, am 30.11.2026 waren es rund 17 MB pro Tag. Logs von Polly («Execution attempt») und `System.Net.Http.HttpClient` gehen erst ab `Warning` hinaus, fehlgeschlagene Versuche also weiterhin. Auf `Information` waren es rund 12 MB pro Tag. Anlass: Am 06.11.2026 rief ein SEO-Crawler rund 6000 Seiten ohne Cache ab. Jede machte rund 11 SQL-Abfragen, die SQL-Spans ergaben 105 MB, und am 07.11. um 12:43 UTC war das Tageslimit erreicht.
- Abfragen in Log Analytics (`log-tauchplaetze-prod`, Logs):
  - Seitenaufrufe pro Tag: `AppRequests | where Name startswith "GET" and ResultCode == "200" and Url !has "/admin" and Url !has "/platform" | summarize Aufrufe = sum(ItemCount) by bin(TimeGenerated, 1d)`
  - Fehler: `AppRequests | where Success == false | summarize sum(ItemCount) by Name, ResultCode` und `AppExceptions | summarize count() by ProblemId, OuterMessage`
  - Volumen pro Tabelle (Tageslimit 0.15 GB): `union withsource = Tabelle App* | where TimeGenerated > ago(1d) | summarize MB = sum(_BilledSize) / 1e6 by Tabelle`
- **Dashboard und Workbook** (`deploy/modules/dashboard.bicep`, `deploy/modules/workbook.bicep`, Abfragen in `deploy/workbooks/operations.json`): Das Dashboard im Portal ist der Einstieg mit Kennzahlen, Prognose-Läufen, Abfluss-Job, DB, CPU, Menschen und Bots, meistbesuchten Plätzen und Gewässern. Das Workbook zeigt die Details in fünf Tabs: Betrieb, Jobs, Datenbank, Kosten (Cost Management, Budget, Log-Volumen), Nutzung. Die Dauer eines Prognose-Laufs folgt aus der RunId (UUID v7) und dem Log am Ende.
- **Menschen und Bots** (Entscheid Marc, 23.10.2026): ohne Cookies, ohne Browser-SDK, ohne Region. Gezählt werden Seitenaufrufe mit Status 200, keine Personen. Bot heisst: Application Insights erkennt ihn (`SyntheticSource`), der Client ist ein Skript, das System ist veraltet (Android bis 7, iOS bis 14) oder der Browser liegt mehr als 12 Versionen hinter dem neuesten. Massenabruf zählt ebenfalls als Bot (Verdacht): Derselbe Client (Browser, System, Gerät) lädt in einer Stunde mehr als 120 Seiten oder mehr als 10 Mal die Anmeldung. Grund: Am 25.10.2026 lud ein Crawler mit aktuellem Chrome rund 7300 Seiten in zwei Stunden und zählte als Mensch. Ein iPad zählt als Desktop.
- **Tageslimit der Logs:** Reset um 14:00 UTC. Am 22.10.2026 griff das Limit um 03:17 Uhr, bis 16:00 Uhr fehlten alle Logs, auch der Prognose-Lauf. Den grössten Teil machten `AppMetrics` und `AppDependencies` aus, darum der Filter oben.
- **Kompression:** Die App komprimiert ihre Antworten mit Brotli oder gzip (Stufe «Fastest»), auch über HTTPS. App Service tut das nicht. Eine Platzseite schrumpft von rund 50 KB auf etwa 10 KB. BREACH findet kein festes Geheimnis: Die Antiforgery-Tokens sind bei jeder Antwort anders verschlüsselt. Statische Dateien liefert `MapStaticAssets` vorkomprimiert. Auch die Höhenraster der 3D-Ansicht (`/3d/`, eigener Typ `application/vnd.tauchplaetze.terrain`) gehen komprimiert hinaus: bei 2 m rund 38 bis 59 statt 79 KB, bei 1 m rund 100 bis 190 statt 314 KB (gemessen 01.12.2026).
- **Server GC bleibt** (Entscheid Marc, 23.10.2026): Der Heap lag bei 250–420 MB, die GC-Pausen erreichten bis 4.5 s pro Minute. Der Vergleich von Pausen und langsamen Seiten ist abgeschlossen (Entscheid Marc, 01.12.2026), die Metrik `dotnet.gc.pause.time` geht nicht mehr hinaus.
- Backups: Point-in-time Restore der Datenbank (7 Tage). Medien zusätzlich lokal bei Marc (Originale).
