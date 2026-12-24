# Architektur und Coding Guidelines

## Prinzipien

- **Vertical Slices nach Fachlichkeit**, nicht Schichten nach Technik. Ein Use Case liegt an einem Ort: `Tauchplaetze.Core/Features/{Slice}/`.
- **CQS: Commands und Queries getrennt** (ADR-002). Eine Query hat **nie** Seiteneffekte. Ein Command hat in der Regel welche. Pro Use Case eine Datei in `Commands/` oder `Queries/` mit Record und Handler.
- **Core und Fassaden.** Nur `Tauchplaetze.Core` greift auf Datenbank, Blob Storage und externe Dienste (Alplakes, MeteoSchweiz, BAFU, Mail) zu. Nach aussen geht das nur über Commands und Queries. `Tauchplaetze.Web` ist eine Fassade: Seiten, Admin, HTTP-Endpunkte und der Host der Background Worker. Fachlogik oder Datenzugriff in einer Fassade ist ein Fehler. Architekturtests halten die Grenze fest.
- **Externe Quellen nie aus einer Anfrage.** Der Worker importiert. Seiten lesen die eigene Datenbank.
- **Einfach vor clever.** Kein MediatR, kein Repository-Pattern über EF Core, kein Event-Bus. Handler sprechen direkt mit dem `DbContext`.

Die Konventionen entsprechen den Projekten **feldnah** und **bau-ticker**.

## Systemübersicht

```mermaid
flowchart LR
    browser["Browser<br/>Besucher und Redaktion"] -- "HTTPS" --> cf["Cloudflare<br/>CDN, Bilder-Cache"]
    cf --> web["Tauchplaetze.Web (Fassade)<br/>Blazor SSR · Admin (Interactive Server)<br/>Endpunkte · ForecastWorker"]
    web -- "Commands, Queries" --> core["Tauchplaetze.Core<br/>Domäne · Handler · EF Core<br/>Clients für Datenquellen"]
    core --> sql[("Azure SQL<br/>Free Offer")]
    core --> blob[("Azure Blob Storage<br/>Medien, Rohdaten, Modelle")]
    core -- "täglicher Import" --> alplakes["Eawag Alplakes API<br/>Seemodelle, Satellit"]
    core -- "täglicher Import" --> meteo["Open-Meteo, MeteoSchweiz<br/>Wetter"]
    core -- "täglicher Import" --> bafu["BAFU (existenz.ch)<br/>Abfluss, Wassertemperatur"]
```

## Stack

| Bereich | Technologie |
|---|---|
| Laufzeit | .NET 10 (LTS) |
| Web | ASP.NET Core, Blazor Web App |
| Render-Modi | Static SSR (öffentlich), Interactive Server (Admin-Bereich, Bearbeiten-Modus) – ADR-001 |
| UI öffentlich | eigenes CSS mit Design Tokens (`design-system.md`), CSS Isolation, kein Komponenten-Framework |
| UI Admin | MudBlazor mit dunklem Theme aus denselben Tokens |
| Karten | Leaflet über schlanken JS-Interop bzw. statisches Einbinden |
| Daten | EF Core 10, SQL Server Provider, NetTopologySuite |
| Datenbank | Azure SQL Database, Free Offer – ADR-003 |
| Storage | Azure Blob Storage (Medien, Rohdaten, ML-Modelle) |
| Bilder | SkiaSharp (Grössen, WebP) |
| HTTP-Clients | `IHttpClientFactory` mit `Microsoft.Extensions.Http.Resilience` |
| Auth | ASP.NET Core Identity, Cookie, Passwort und Passkeys (`cms.md`, «Passkeys») |
| Lokale Entwicklung | .NET Aspire (`Tauchplaetze.AppHost`) mit SQL Server und Azurite im Container |
| Observability | OpenTelemetry über `ServiceDefaults`, Application Insights in Produktion |
| ML (Phase 2) | ML.NET mit LightGBM |
| Tests | xUnit v3 (Microsoft Testing Platform), Testcontainers (MsSql), Mono.Cecil und Roslyn (Regeltests) |

## Projektstruktur

```
src/
├── Tauchplaetze.slnx
├── Tauchplaetze.Core/              Domäne, Handler, Infrastruktur – einziger Zugang zu DB, Storage, externen Diensten
│   ├── Features/
│   │   └── {Slice}/
│   │       ├── Commands/           ein Use Case je Datei: Command-Record + Handler (+ Result)
│   │       ├── Queries/            ein Use Case je Datei: Query-Record + Handler, ohne Seiteneffekte
│   │       ├── {Slice}Dtos.cs      Ergebnis-Typen, die Fassaden sehen
│   │       ├── {Slice}Module.cs    Registrierung des Slice (ICoreModule)
│   │       └── …                   Domänenlogik des Slice (internal)
│   ├── Data/
│   │   ├── TauchplaetzeDbContext.cs
│   │   ├── Entities/
│   │   ├── Configurations/         IEntityTypeConfiguration je Entität
│   │   └── Migrations/
│   └── CrossCutting/
│       ├── UseCases/               ICommandHandler, IQueryHandler, Unit, HandlerRegistration
│       ├── Modules/                ICoreModule, Assembly-Scan
│       ├── Storage/                Blob-Zugriff (IMediaStorage, IRawDataStorage)
│       ├── Locks/                  Sperre für Jobs
│       └── Time/                   TimeProvider, Lokalzeit Europe/Zurich
├── Tauchplaetze.Web/               Fassade: Blazor-Seiten, Admin, Endpunkte, Worker-Host
│   ├── Components/                 App.razor, Routes.razor, Layouts (PublicLayout, AdminLayout)
│   ├── Features/
│   │   └── {Slice}/                Seiten (.razor), Komponenten, Endpunkte, Worker des Slice
│   ├── Localization/               *.resx, *.en.resx, *.fr.resx, *.it.resx
│   ├── wwwroot/                    tokens.css, base.css, Schriften, Icons
│   └── Program.cs
├── Tauchplaetze.ServiceDefaults/   OpenTelemetry, Health Checks, Resilience (Aspire-Standard)
├── Tauchplaetze.AppHost/           Aspire: Web, SQL Server, Azurite
├── Tauchplaetze.Core.Tests/        Unit- und Integrationstests der Handler, ArchitectureTests
└── Tauchplaetze.Web.Tests/         Tests der Fassade (Routing, Lokalisierung, Endpunkte)
```

Später möglich: `Tauchplaetze.Cli` als zweite Fassade (Import, Training des Modells, Smoke Tests). Wie bei bau-ticker.

## Slices

| Slice | Core (Handler, internal) | Web (Fassade) |
|---|---|---|
| `DiveSites` | Queries `GetDiveSites`, `GetDiveSite` (mit Weiterleitung bei altem Slug), `GetDiveSitesNearby`, `ResolveSlug`, `GetPublicRevisions`, `ComparePublicRevisions` | Seiten Verzeichnis, Tauchplatz, Karte |
| `WaterBodies` | Command `SeedWaterBodies`; Queries `GetWaterBodies`, `GetWaterBody`, `GetWaterBodyConditions` | Gewässerseite, Gewässer-Übersicht |
| `Forecasts` | Commands `RunForecast`, `RecalculateForecast` (später); Queries `GetSiteForecast`, `GetBestSites`, `GetForecastStatus`; Quellen `ForecastSources` mit `SourceRecorder` (Rohdaten, Status pro Call); Rechenkern `DiveIndexCalculator`, `ThermoclineDetector`, `DataLevelRule`; Clients `AlplakesClient`, `OpenMeteoClient`, `SwissMetNetClient`, `HydroClient` | Startseite «Wo tauchen?», `ForecastWorker` (BackgroundService, ruft `RunForecast`) |
| `Editorial` | Commands `ImportDiveSites`, `ProposeDiveSite`, `ProposeChange`, `WithdrawRevision`, `ApproveRevision`, `RejectRevision`, `RedactRevision`, `ArchiveDiveSite`, `RestoreRevision`, für Füllstationen `ProposeFillingStation`, `ProposeFillingStationChange`, `RestoreFillingStationRevision`, `RedactFillingStationRevision`, `ArchiveFillingStation`, `BackfillFillingStationRevisions` (freigeben, ablehnen und zurückziehen sind dieselben Commands wie bei den Plätzen), `UploadMedia`; Queries `GetDiveSitesForEditing`, `GetDiveSiteForEditing`, `GetPendingRevisions`, `GetRevisions`, `CompareRevisions`, `GetMyProposals`, für Füllstationen `GetFillingStationsForEditing`, `GetFillingStationForEditing`, `GetPublicStationRevisions`, `GetStationPhotos`; Speicher der Versionen in Blob Storage (`IRevisionStore`) | Bearbeiten-Modus auf der Website, «Meine Vorschläge» im Profil, Moderation unter `/admin`, Konten und Prognose unter `/admin/plattform` |
| `Translations` | Command `TranslateSiteText`; Query `GetTranslationAllowance`; `ITextTranslator` mit der Claude API (`ClaudeTextTranslator`), `MarkdownStructure`, `TranslationQuota` | Button «Automatisch übersetzen» in den Sprach-Tabs von Bearbeiten-Modus und CMS |
| `Media` | Queries `GetMediaVariant`; Bildverarbeitung | Endpunkt für Bildauslieferung (falls nicht direkt aus Blob) |
| `Accounts` | Identity-Store, Commands `Register`, `ConfirmEmail`, `UpdateProfile`, `AssignRole`, `BlockAccount`, `DeleteAccount`, `DeleteUnconfirmedAccounts`, `EnsureAdmins`, `SignInWithPasskey`, `AddPasskey`, `RemovePasskey`; Query `GetPersonalData` | Login, Registrierung, Passkeys, Profil, «Meine Daten» mit Download, `UnconfirmedAccountsWorker` |
| `Reports` (Phase 1) | Commands `SubmitReport`, `HideReport`; Queries `GetReports` | Meldeformular, Admin-Liste |
| `FillingStations` | Erstbestand (Seed), Queries für die Seite «Füllstationen», die Seite einer Station und die Kachel der Platzseite (Story 016). Den Abgleich mit dem SUSV macht der Slice `Susv` (`ImportSusvFillingStations`): Er schreibt Versionen über den Slice `Editorial`. `Susv` und `Editorial` nutzen `FillingStations`, nicht umgekehrt; die Kanten `Editorial` → `FillingStations` und `Susv` → `Editorial` sind ein Entscheid von Marc vom 23.12.2026 | Seiten «Füllstationen», Kachel auf der Platzseite |
| `BuddyGroups` (Phase 1) | Commands, Queries | Admin-Seiten, Links |
| `Seo` | Query `GetSitemapEntries` (im Slice `DiveSites`) | `sitemap.xml` (`Sitemap`), `robots.txt` (`RobotsTxt`) und die Weiterleitungen nach Host (`HostRedirects`) liegen in `CrossCutting/Hosting` |
| `Mail` | Commands `ProcessMailQueue`, `ReplayDeadLetters`, `DeleteDeadLetters`, `CheckDeadLetters`; Query `GetMailQueueStatus`. Queue, Dispatcher, Vorlagen und Layout in `CrossCutting/Mail` (ADR-010) | `MailQueueWorker`, `DeadLetterMonitorWorker`, Seite `/admin/plattform/queues` |
| `Content` | Query `ExportContent`, `GetContentSyncStatus`; Commands `ImportContent`, `PullContentFromSource` (ADR-011) | Seite `/admin/plattform/inhalt`, Endpoints `/platform/inhalt/export` und `/api/platform/content-export` |
| `Jobs` | Commands `BeginJobRun`, `EndJobRun`; Queries `GetJobs`, `GetJobRuns`; Zeitpläne `JobSchedules`, laufende Jobs im Speicher `JobActivity` | `JobRunner` für alle Worker ausser der Prognose, Seite `/admin/plattform/jobs` |
| `Analytics` | Commands `RecordPageRequest`, `RecordResponse`, `FlushUsage`, `RecordAppStart`; Queries `GetUsageReport`, `GetLiveUsage`; Zählung im Speicher `UsageCollector` (Story 011, Story 012, ADR-014) | Middleware `UsageCounting`, `UsageFlushWorker`, Seite `/admin/plattform/analyse`, Verkehr auf der Übersicht `/admin` |
| `Operations` | Command `MigrateDatabase` | Start der Web-App (`Database:PrepareOnStartup`, lokal mit Aspire) |

Derselbe Slice-Name in Core und Web meint dasselbe Thema.

Die erlaubten Abhängigkeiten zwischen den Slices im Core stehen in `ArchitectureTests` (`AllowedSliceDependencies`). Ein Regeltest mit Mono.Cecil prüft sie. Eine neue Kante braucht einen Entscheid (Entscheid Marc).

## Ein Use Case

Contracts in `Tauchplaetze.Core/CrossCutting/UseCases`:

```csharp
namespace Tauchplaetze.Core.CrossCutting.UseCases;

public interface ICommandHandler<in TCommand, TResult>
{
    Task<TResult> Handle(TCommand command, CancellationToken ct = default);
}

public interface IQueryHandler<in TQuery, TResult>
{
    Task<TResult> Handle(TQuery query, CancellationToken ct = default);
}

public readonly record struct Unit
{
    public static readonly Unit Value = new();
}
```

Eine Query (`Features/DiveSites/Queries/GetDiveSitesNearby.cs`):

```csharp
namespace Tauchplaetze.Core.Features.DiveSites.Queries;

public record GetDiveSitesNearbyQuery(double Latitude, double Longitude, int RadiusKm, DateOnly Date);

internal class GetDiveSitesNearbyHandler(TauchplaetzeDbContext dbContext)
    : IQueryHandler<GetDiveSitesNearbyQuery, IReadOnlyList<DiveSiteRankingDto>>
{
    public async Task<IReadOnlyList<DiveSiteRankingDto>> Handle(GetDiveSitesNearbyQuery query, CancellationToken ct = default)
    {
        var origin = GeoPoint.Create(query.Latitude, query.Longitude);

        return await dbContext.DailyForecasts
            .Where(f => f.Date == query.Date)
            .Where(f => f.DiveSite.Status == DiveSiteStatus.Published)
            .Where(f => f.DiveSite.Location.IsWithinDistance(origin, query.RadiusKm * 1000))
            .OrderByDescending(f => f.DiveIndex)
            .Select(f => new DiveSiteRankingDto(/* … */))
            .ToListAsync(ct);
    }
}
```

Ein Command (`Features/Editorial/Commands/CreateDiveSite.cs`):

```csharp
namespace Tauchplaetze.Core.Features.Editorial.Commands;

public record CreateDiveSiteCommand(string Name, int WaterBodyId, double Latitude, double Longitude, string EditorId);

public record CreateDiveSiteResult(Guid Id, string Slug);

internal class CreateDiveSiteHandler(TauchplaetzeDbContext dbContext, TimeProvider time)
    : ICommandHandler<CreateDiveSiteCommand, CreateDiveSiteResult>
{
    public async Task<CreateDiveSiteResult> Handle(CreateDiveSiteCommand command, CancellationToken ct = default)
    {
        // Validate, create entity, compute content level, write revision 1, save.
    }
}
```

Regeln:

- Datei- und Klassenname: `{UseCase}.cs` enthält `{UseCase}Command` bzw. `{UseCase}Query`, `{UseCase}Handler` und optional `{UseCase}Result`.
- Namespaces: `Tauchplaetze.Core.Features.{Slice}.Commands` und `Tauchplaetze.Core.Features.{Slice}.Queries`.
- **Handler sind `internal`.** Die Fassade injiziert den Contract (`IQueryHandler<GetDiveSitesNearbyQuery, IReadOnlyList<DiveSiteRankingDto>>`).
- Commands tragen die Benutzer-ID als Wert (`string EditorId`), nicht den `ClaimsPrincipal`.
- Ein fachlich erwarteter Fehler ist ein Ergebnis (z.B. `NotFound`, `Conflict`), keine Exception.
- `AddHandlers()` registriert alle Handler des Core per Assembly-Scan. Jeder Slice registriert seine übrigen Dienste in `{Slice}Module.cs` (`ICoreModule`). Ein neuer Slice ändert keine zentrale Datei. `ArchitectureTests` prüft, dass `CoreRegistration.cs` keinen Typ aus `Tauchplaetze.Core.Features` nennt. Ebenso prüft es, dass ein `{Slice}Module` nur Typen des eigenen Slice anmeldet. Querschnitt-Module wie Mail dürfen Typen der Slices per Scan anmelden.

### Geteilte Logik

Logik, die mehrere Handler eines Slice brauchen, liegt als `internal` Klasse im Slice-Ordner (z.B. `DiveIndexCalculator`, `ContentLevelRule`). Logik, die mehrere Slices brauchen, liegt in `CrossCutting`. Kein «Shared»-Projekt für Fachlogik.

## Render-Modi

| Bereich | Modus | Begründung |
|---|---|---|
| Öffentliche Seiten | Static SSR, Enhanced Navigation | SEO, schnell, cachebar, keine Verbindung pro Besucher |
| Tagesauswahl, Filter | Links mit Query-Parametern (`?date=2026-10-18`) | bleibt SSR, jede Variante ist cachebar und teilbar |
| Karten, Galerie | kleines JavaScript-Modul, progressiv | kein WASM nötig |
| Admin-Bereich `/admin` (Moderation und Plattform) | Interactive Server mit MudBlazor | reiche Editoren ohne JS-Framework, wenige gleichzeitige Verbindungen |
| Bearbeiten-Modus `/{lang}/tauchplaetze/{slug}/bearbeiten`, neuer Platz `/{lang}/tauchplaetze/neu` | Interactive Server im Layout der Website, ohne MudBlazor (Formular-Bausteine `Components/Forms`) | Mitwirkende bleiben im Design der Website. Nur hinter Anmeldung, also wenige Verbindungen. Links laden die ganze Seite (`site.js`). Die Editoren auf der Karte (`editor.js`) laden alle interaktiven Seiten, ohne MudBlazor. |
| Login | Static SSR mit Formular | Identity-Standard |

Interactive WebAssembly ist bewusst nicht vorgesehen. Wird es später nötig, kommt ein Projekt `Tauchplaetze.Web.Client` dazu.

## Caching

Stand 23.10.2026 (Entscheid Marc): Output Cache für die öffentlichen Seiten in Betrieb. Anlass: Ein Scraper holte am 23.10.2026 rund 400 Seiten in 3 Minuten, SQL Basic (5 DTU) lief voll, Antworten bis 31 s, dazu 500er. Ein Upgrade der Datenbank kommt nicht in Frage (Kosten).

- **Seiten im Cache** (`[OutputCache(PolicyName = PublicPageCache.Policy)]`): Startseite, Verzeichnis, Platz, Versionen eines Platzes, Gewässer, Gewässerseite, Echolot, Füllstationen, Seite einer Füllstation. Nicht im Cache: Seiten mit Formular (POST) wie «Über» und die Konto-Seiten, Bearbeiten, Melden, Admin.
- **Nur ohne Anmeldung.** Angemeldete Konten sehen immer die frische Seite (Standard des Output Cache).
- **Dauer:** `OutputCache:Minutes` (Standard 60), nie über Mitternacht (Schweizer Zeit) hinaus. Sonst stimmen «heute», die Linie «jetzt» im Wetter und das Alter des Abflusses nicht mehr. 0 schaltet den Cache aus (Tests).
- **Invalidieren:** Jeder Command leert alle Seiten (Tag `public`), ausser Commands ohne Wirkung auf öffentliche Seiten (Anmeldung, Mail-Queue, Upload ohne Freigabe, Übersetzung im Editor). Die Liste steht in `CommandCacheEviction` (Core). Der Core umhüllt damit jeden Command Handler und leert jeden angemeldeten Cache (`IPublicCache`): zuerst den Daten-Cache, dann den Output Cache. Ein neuer Command leert so im Zweifel zu viel, nie zu wenig. Der Abfluss-Job leert nur Seiten mit Abfluss (Tag `discharge`), der Pegel-Job nur Seiten mit Seepegel (Tag `lake-level`). Das Echolot trägt beide Tags. Ein Ergebnis mit `IPublicChange` meldet selbst, ob sich eine Seite geändert hat. Ohne Änderung bleibt der Cache, etwa nach einem 3D-Lauf ohne neues Raster (Entscheid Marc, 30.11.2026). Nach einer Exception leert der Command immer. Feinere Tags pro Platz (`site:{id}`) lohnen sich nicht: Änderungen sind selten.
- **Variation:** Pfad (enthält die Sprache), alle Query-Parameter, das Cookie `tp_area` der Startseite, Enhanced Navigation von Blazor.
- **Antiforgery-Cookie:** Blazor setzt es bei jeder Seite. Eine Antwort mit Cookie speichert der Output Cache nicht, Bots ohne Cookies füllten ihn so nie. Auf den Seiten im Cache entfernt `PublicPageCache` das Cookie. Diese Seiten haben kein Formular mit POST. Ein anderes Cookie (z.B. `tp_area` nach einer Wahl) verhindert das Speichern weiterhin.
- **Leeren auch nach einer Exception:** Ein Command kann vorher schon einen Teil gespeichert haben (Prognose-Lauf).
- **Bekannte Lücke:** Beginnt ein Render vor dem Speichern und legt die Seite nach dem Leeren ab, bleibt der alte Stand bis zum Ablauf im Cache (höchstens 60 Minuten). Bewusst in Kauf genommen.
- **Treffer aus dem Cache** kommen vor dem Rate Limit (`UseOutputCache` vor `UseRateLimiter`). Sie zählen nicht und warten nie hinter Seiten, die rendern.
- **Mehrere Anfragen auf dieselbe Seite** ohne Eintrag im Cache rendern nur einmal (Locking des Output Cache).
- Speicher: höchstens 100 MB (Standard), rund 1700 Seiten zu etwa 50 KB.
- **Daten-Cache** (Entscheid Marc, 02.12.2026): Anlass ist die Telemetrie vom 30.11.2026. Ein Crawler ruft jede der über 2000 Seiten nur einmal ab, darum rendern bei den Platzseiten mindestens 52 % neu. Die grössten Abfragen dort lesen Messwerte und SUSV-Einträge, die für alle Sprachen und für viele Plätze gleich sind. `PublicDataCache` hält diese Daten im Speicher der App (`IMemoryCache`):
  - **Was:** die Stationen jedes Platzes (Abfluss, Pegel, eigene Schwellen; ein Eintrag für alle Plätze), pro Abfluss-Station Messwert und Stunden der 7-Tage-Kurve, pro Pegel-Station der Messwert, alle sichtbaren SUSV-Einträge (`SusvRules.Shown`) mit Plätzen und Texten in allen Sprachen. Gecacht werden die Rows, nicht das Ergebnis: Einordnung, «veraltet», die Kurve der letzten 48 Stunden und der Text in der Sprache rechnet jede Query mit der Uhr der Anfrage.
  - **Key:** sprachneutral und an der Quelle, nicht am Platz: `hydro-stations`, `discharge:{Station}`, `lake-level:{Station}`, `susv`, `fillingstations` (öffentliche Füllstationen, Story 016), jeweils mit dem Schweizer Kalendertag (`discharge:2091:2026-12-02`). Nach Mitternacht gilt so nie ein Eintrag von gestern, auch wenn der Job noch nicht lief.
  - **Dauer:** wie der Output Cache (`OutputCache:Minutes`), nie über Mitternacht hinaus. 0 schaltet beide Caches aus.
  - **Invalidieren:** dieselben Tags wie der Output Cache. Jeder Eintrag trägt `public`, die Messwerte zusätzlich `discharge` bzw. `lake-level`. Der Abfluss-Job leert also nur die Abflüsse, der Pegel-Job nur die Pegel, jeder andere Command alles, auch das Bestätigen und Ändern eines SUSV-Eintrags. `IPublicChange` gilt wie beim Output Cache. Wird ein Tag geleert, während ein Eintrag lädt, verfällt der Eintrag sofort.
  - **Laden:** Fragen mehrere Anfragen denselben Eintrag gleichzeitig, lädt nur eine. Sie lädt in einem eigenen Scope mit eigenem `DbContext`, weil Layout und Seite gleichzeitig rendern. Nach einem Fehler beim Laden lädt die nächste Anfrage neu, auch wenn niemand mehr auf den Fehler wartete. Alle Anfragen teilen dieselben Objekte: Queries lesen sie nur.
  - **Warum nicht `HybridCache`:** `HybridCache` prüft das Leeren nach Tag über die Zeit des `TimeProvider` aus der DI: Ein Eintrag gilt als geleert, wenn er nicht später als das Leeren entstand. Mit der festen Uhr der Tests verfällt so jeder Eintrag nach dem ersten Leeren sofort. Den Stampede-Schutz und das Leeren nach Tag deckt `PublicDataCache` selbst ab.
  - **Bekannte Lücken:** Ein Schreiben ohne Command (direkt in der Datenbank, eine zweite Instanz) leert den Cache nicht. Der alte Stand bleibt dann bis zum Ablauf (höchstens 60 Minuten). Bei mehreren Instanzen hat jede ihren eigenen Cache; heute läuft eine. Nicht im Cache: die Daten des Platzes selbst (Texte, Fotos, Hinweise der Redaktion, Prognose). Sie hängen am Platz und an der Sprache.
  - **Decorator:** Der Wrapper um die Command Handler ist ein offener generischer Typ im Core. `AddHandlers` und die `ArchitectureTests` zählen offene generische Typen nicht als Use Case (`HandlerRegistration.IsUseCase`, Entscheid Marc, 02.12.2026). Ein Use Case hat immer einen festen Command und ein festes Ergebnis.
- **Gesamtzustand der Daten im Kopf** (Info-Menü, `GetDataHealth`): 5 Minuten im Speicher der App (`IMemoryCache`), wie die Sitemap. Mit dem Output Cache der Seite kann er bis rund 65 Minuten alt sein; kein Command leert ihn, bewusst in Kauf genommen. Scheitert die Abfrage, fehlt nur die Zeile im Info-Menü. Das Layout fragt ihn in einem eigenen Scope ab: Layout und Seite rendern in Static SSR gleichzeitig und dürfen sich keinen `DbContext` teilen.
- Bilder: lange Cache-Dauer (`immutable`), Dateiname enthält die Version. Cloudflare davor ist ein späterer Ausbau.

## Security-Header

Jede Antwort trägt `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: strict-origin-when-cross-origin`, `Permissions-Policy` (Standort nur für die eigene Seite) und eine CSP `script-src 'self' 'sha256-…'; frame-ancestors 'none'; object-src 'none'; base-uri 'self'` (`SecurityHeaders`, `ContentSecurityPolicy`, Security-Review 20.10.2026). HSTS ein Jahr ausserhalb von Development. Blazor setzt keine eigene CSP, Antiforgery kein eigenes `X-Frame-Options`. **Skripte** laufen nur aus eigenen Dateien (Entscheid Marc, 20.12.2026). Eingeschleuster Code läuft so nicht, auch nicht im Admin-Bereich. Einzige Ausnahme ist die Import Map von Blazor. Sie steht inline und ist pro Build gleich, darum genügt ihr Hash, und der Output Cache funktioniert ohne Nonce. JSON-LD ist kein ausführbares Skript und braucht keine Erlaubnis. Ein neues Inline-Skript, `onclick` im HTML oder ein Skript von einem fremden Host bleibt blockiert: Code gehört in eine Datei unter `wwwroot/js`. Stile begrenzt die CSP nicht, MudBlazor und Leaflet setzen sie inline.

## Background Worker

- `ForecastWorker` (BackgroundService) im Web-Host. Er enthält nur Zeitplan und Aufruf des Commands `RunForecast`.
- Ein Lauf hält eine Sperre (Blob Lease). Mehrere Instanzen laufen nie gleichzeitig.
- Die übrigen Worker laufen über den `JobRunner`: Er meldet Start und Ende jedes Laufs an den Core (`BeginJobRun`, `EndJobRun`). Die Plattform zeigt daraus «Jobs» (`cms.md`). Eine Exception geht nach dem Melden an den Worker zurück, sein Log bleibt gleich (die Alerts suchen diese Texte). Ein Fehler beim Melden stört den Job nie.
- Zeitpläne stehen an einem Ort (`JobSchedules`). Worker und Plattform lesen sie dort.
- App Service muss «Always On» haben (B1 erlaubt das), sonst schläft der Worker ein.

## Konfiguration und Secrets

- Lokal: User Secrets und Aspire.
- Produktion: App-Service-Einstellungen. Zugriff auf SQL und Blob über **Managed Identity** (Entra-Authentifizierung), keine Passwörter im Connection String.
- Secrets nie im Repository.
- Optionen typisiert (`IOptions<T>`) und beim Start validiert (`ValidateOnStart`).
- Settings mit Defaults im Code **und** in `appsettings.json`. Ein Test hält beide gleich. Im Betrieb überschreibbar als App Setting (`Section__Key`).

## Fehler und Edge Cases

- Ein Command validiert seine Eingabe selbst. Ungültige Eingabe ergibt ein Ergebnis mit Fehlern, keine Exception.
- **Leer ist nicht dasselbe wie unbekannt.** Ein fehlender Wert (`null`) heisst «nicht erhoben» oder «keine Daten». Eine leere Liste heisst «keins». Beides wird unterschieden, gespeichert und getestet. Bei der Prognose ist ein fehlender Messwert nie `0`.
- **Nicht raten.** Lässt sich ein Wert nicht zuverlässig bestimmen, bleibt er leer. Lieber eine Lücke als eine falsche Angabe.
- **Datenalter zeigen.** Ein alter Wert erscheint nie als aktueller.
- Failures externer Services halten den Betrieb nicht an, werden aber sichtbar (Log, Status des Laufs im Admin). Der Lauf schreibt einen Teilerfolg. Die Seite zeigt das Datenalter.
- Unbekannter Slug: zuerst `SlugRedirects` prüfen (301), sonst 404.

## Coding Guidelines

### Sprache

| Ebene | Sprache |
| :-- | :-- |
| Bezeichner, Typen, Felder, API, Log-Meldungen | Englisch |
| Kommentare, Specs, ADRs, README, Commit-Nachrichten | Deutsch (Schweizer Schreibweise, «ss»), IT-Begriffe englisch |
| Oberfläche | aus `.resx` in DE, EN, FR, IT (siehe `i18n.md`) |
| `AGENTS.md` | Englisch in ASD-STE100 |
| Gespräch mit Marc im Chat | Deutsch |

Entscheid Marc, 17.10.2026: Kommentare und Commits deutsch wie bei bau-ticker (offener Punkt #15 erledigt).

Fachbegriffe übersetzt man nicht frei, sondern nach [ubiquitous-language.md](ubiquitous-language.md).

**IT-Begriffe englisch im Original.** Im deutschen Fliesstext von Kommentaren, Specs, ADRs, README und Commit-Nachrichten stehen IT-Begriffe so, wie die Fachwelt sie nennt, nicht eingedeutscht. Also Storage (bzw. konkret Blob, Container), Cache, Queue, Lock, Run, Query, API bzw. Interface, Timestamp, Raw Data, Retry, Backfill, Call, Key, Row, Column, Deployment, Contract und Contract Test, Background Service, Output Cache. Nicht «Ablage», «Zwischenspeicher», «Warteschlange», «Sperre», «Abfrage», «Schnittstelle», «Zeitstempel», «Rohdaten», «Wiederholung» (eines Calls), «Aufruf», «Schlüssel», «Zeile», «Spalte», «Vertrag», «Hintergrunddienst». **Deutsch bleiben** die eingebürgerten Wörter Domäne, Datensatz, Datenbank, Verbindung, Dienst, Abruf, Lauf (des Prognose-Jobs) und alle Fachbegriffe aus `ubiquitous-language.md` (Tauchplatz, Sprungschicht, Tauch-Index, Ausbaustufe, Datenstufe …). Was Oberfläche ist, folgt `i18n.md` und `ux.md`.

Razor-Komponenten und Seiten heissen englisch (`DiveSitePage`, `ForecastRanking`). Die **URLs** folgen `seo.md`.

### C#

- Microsoft-Konventionen, moderne C#-Features (Records, Primary Constructors, Collection Expressions, Pattern Matching).
- **Kein `Async`-Suffix:** `GetAll()`, nicht `GetAllAsync()`. Ausgenommen sind Framework Contracts, die den Namen vorgeben.
- Felder in camelCase ohne `_`-Präfix, statische Felder und Konstanten PascalCase (IDE1006, im Build erzwungen).
- **Geschweifte Klammern bei `if`/`else` immer**, auch bei Einzeilern (IDE0011, im Build erzwungen).
- `TreatWarningsAsErrors`, `Nullable` und Code-Stil im Build sind an (`Directory.Build.props`, `.editorconfig`). Ein überflüssiges `using` ist ein Fehler.
- Package Versions zentral in `Directory.Packages.props`.
- `CancellationToken ct` wird durchgereicht.
- **Zeit nur über `TimeProvider`.** `DateTime.Now`, `DateTime.UtcNow`, `DateTime.Today`, `DateTimeOffset.Now` und `DateTimeOffset.UtcNow` sind in Core und Web gesperrt (RS0030, `src/BannedSymbols.txt`, im Build erzwungen).

### Code-Dokumentation

- **Der Code ist die Dokumentation.** Namen, Typen und kleine Methoden sagen, was geschieht. Was sich aus dem Code lesen lässt, wird nicht noch einmal beschrieben.
- **Im Zweifel «Extract Method» statt Kommentar.** Braucht ein Block eine Erklärung, wird er zu einer Methode, deren Name sagt, *was* sie tut – nicht *wie*: `IsStale(observation)` statt eines Kommentars «prüft, ob der Satellitenwert älter als 14 Tage ist» über drei Zeilen Datumsrechnung.
- **Wenn dokumentiert wird, dann mit XML-Doc** (`///` mit `<summary>`, wo sinnvoll `<param>`, `<returns>`, `<remarks>`, `<see cref="…"/>`), damit es in der Code Completion erscheint. Nicht wiederholen, was der Name sagt, sondern das Warum, nicht offensichtliche Randbedingungen und verwandte Typen.

  | Element | XML-Doc |
  | :-- | :-- |
  | Interfaces und ihre Members | **Pflicht** – dort gibt es keinen Code, der erklärt |
  | `public` und `protected` | optional – wo der Name allein nicht reicht |
  | `private` und `internal` | nicht erwartet – der Code ist die Erklärung |
- **Kommentare sind die Ausnahme.** Im Zweifel kein Kommentar. Design, Geschichte und Alternativen gehören in Specs und ADRs, nicht in den Code.
- **Nur mit echtem Mehrwert, so kurz wie möglich.** Ein Kommentar sagt, was der Code nicht zeigen kann: eine Eigenheit einer externen API, ein Fall aus dem Betrieb, eine bewusst verworfene Alternative. In der Regel ein Satz, bevorzugt im `<remarks>` des Members.
- **Ein XML-Kommentar hat höchstens 6 Zeilen** (Entscheid Marc, 02.12.2026). Braucht er mehr, gehört das Design in die Spec. Der Kommentar verweist auf den Abschnitt. Ein Regeltest in `ArchitectureTests` prüft es. Ausnahmen stehen dort in einer Liste, jede mit Grund.
- Belege mit Datum, wo eine Regel aus einem echten Fall stammt («Spike 17.10.2026: …»), und Verweise auf ADR oder Spec-Abschnitt statt sie zu wiederholen.
- **Keine Kommentare in Method Bodies** im Produktivcode. Ausgenommen sind Tests (`// Arrange` …), Migrations, erzeugter Code und Anweisungen an Werkzeuge (`// language=regex`, `// ReSharper disable`). Ein Regeltest (Roslyn) prüft es.

### Schreiben

Gilt für Kommentare, Specs, ADRs, README und Commit-Nachrichten.

- **Deutsch nach den Grundsätzen von ASD-STE100:** kurze Sätze, eine Aussage pro Satz, Aktiv statt Passiv, keine Füllwörter. Keine Gedankenstriche oder Semikolons, die zwei Aussagen verbinden: zwei Sätze schreiben.
- **Die Stärke einer Anforderung bleibt:** «muss», «soll» und «kann» nicht gegeneinander tauschen.
- **Englischen Text in ASD-STE100** (Simplified Technical English) schreiben, mit dem Skill in [`.claude/skills/asd-ste100/`](../.claude/skills/asd-ste100/SKILL.md).
- Oberflächentexte folgen `ux.md` und `i18n.md`, nicht diesem Abschnitt.

### Commits und Pull Requests

- **Format nach [Conventional Commits](https://www.conventionalcommits.org/):** `typ(bereich): Beschreibung`, etwa `feat(forecasts): Sprungschicht aus dem Profil bestimmen`. Typen: `feat`, `fix`, `docs`, `refactor`, `test`, `build`, `ci`, `chore`. Der Bereich ist der Slice-Name in Kleinbuchstaben (`forecasts`, `divesites`, `editorial` …) oder ein Querschnitt (`specs`, `agents`, `infra`).
- **Der PR-Titel folgt demselben Format.** Beim Squash-Merge wird er zum Commit-Titel auf `main`.
- **Die Beschreibung des PR wird zur Commit-Nachricht.** Darum kurz: wenige Sätze, was sich ändert und warum. Kein HTML, keine Links oder Verweise auf Claude, keine Sitzungs-IDs, kein `Co-Authored-By`. Einzelheiten gehören in die Specs.
- Die Sprache folgt dem Abschnitt «Schreiben»: Deutsch, IT-Begriffe englisch.
- Vor jedem Push läuft der Review (`.claude/skills/review/`).

## Testing

### Was getestet wird

- **Ein Test muss sich lohnen.** Getestet wird, wo das Prüfen von Logik einen echten Nutzen bringt: Er fängt einen Fehler, den man sonst erst im Betrieb sähe, oder hält eine Regel fest, die leicht unbemerkt bricht. Coverage ist kein Ziel.
- **Kein Test doppelt.** Vor einem neuen Test prüfen, ob die Regel schon getestet ist. Derselbe Fall nicht auf mehreren Ebenen (Handler, HTTP), ausser die Ebene zeigt etwas Eigenes (HTTP: Anmeldung, Routing, Sprachpräfix, Output Cache). Varianten derselben Regel als Theory. Asserts auf sichtbaren Text oder `data-`-Attribute, nicht auf CSS-Klassen und Markup.
- **Black-Box-Tests.** Das System under Test (SUT) wird über seine öffentliche API getestet. Für die erwarteten Fälle wird der Input gegeben und der erwartete Output geprüft. Keine Prüfung interner Zustände, privater Members oder der Reihenfolge interner Calls. So überlebt ein Test jedes Refactoring, das das Verhalten nicht ändert.
- **Was ist das SUT?** Getestet wird, was die Regel trägt: ein Use Case oder ein einzelner Baustein.
  - **Ein Use Case** wird über seinen Handler oder über HTTP getestet.
  - **Eine `internal` Klasse darf direkt getestet werden, wenn sie selbst das SUT ist**, etwa `DiveIndexCalculator`, `ThermoclineDetector`, `ContentLevelRule` oder ein Parser einer Datenquelle. Dafür gibt es `InternalsVisibleTo`. Auch dann gilt Black-Box.
  - **Arrange und Assert dürfen die Datenbank direkt nutzen**, wenn die Regel den gespeicherten Zustand betrifft (Idempotenz: «ein zweiter Lauf schreibt keine zweite Row», Revisionen) oder wenn sich die Ausgangslage über keinen Command herstellen lässt (ein Prognose-Lauf von gestern, ein alter Snapshot).
  - **Sonst über Commands und Queries.**
- **Verhalten, nicht Mapping.** Keine Tests, die nur Eigenschaften durchreichen oder einen Mock Call zählen. Getestet wird ein Mapping erst, wenn es entscheidet (Fallbacks, Umrechnungen wie m/s in Bft, Regeln wie «leer ist nicht unbekannt»).
- **Lohnt sich:** Tauch-Index und Teilwerte, Sprungschicht-Erkennung, Datenstufe und Ausbaustufe, Revisionen und Wiederherstellen, Slug-Redirects, Umkreissuche, Fallback der Sprachen, Verhalten bei fehlenden oder alten Daten, Parser mit **echten Antworten** der Quellen als Fixtures.
- **Ein Fehler, der einmal vorkam, bekommt einen Test**, der ihn beim Namen nennt.
- **Arrange / Act / Assert** als Kommentare (`// Arrange`, `// Act`, `// Assert`) trennen die drei Phasen jeder Testmethode. Tests ohne Setup dürfen `// Arrange` weglassen. Ist die erwartete Exception die Assertion, ist `// Act & Assert` zulässig. Prüft ein Test eine Abfolge, dürfen sich `// Act` und `// Assert` wiederholen. Eine Begründung steht über `// Arrange`, nicht im Phasenkommentar.
- **Test-Namen sind deutsche Sätze**, die die Regel aussprechen: `Ohne_Satellitenwert_der_letzten_14_Tage_ist_die_Klarheit_unbekannt` (Umlaute als ae/oe/ue).

### Aufbau

- **xUnit** mit `Assert`. **Keine Mocking Library.** Stattdessen kleine handgeschriebene Test Doubles (z.B. ein `HttpMessageHandler`, der gespeicherte Antworten liefert, ein fester `TimeProvider`).
- Reine Logik (Rechner, Regeln, Parser): Unit Tests ohne Datenbank.
- **Handler mit Datenbank: Testcontainers mit SQL Server.** Grund: Geodaten (`geography`) und die Umkreissuche laufen nicht im InMemory-Provider. Ein Container je Testlauf (Collection Fixture). Das Schema entsteht über die echten **Migrationen**. Vor jedem Test leert ein Reset alle Tabellen. Ein Test prüft, dass das Modell dem letzten Migrations-Snapshot entspricht (`HasPendingModelChanges`).
- **Ohne Docker** werden die SQL-Tests lokal sichtbar **übersprungen** (mit Grund), nicht still grün. In der CI (`CI=true`) wird nie übersprungen.
- **Integration Tests** der Fassade starten die App In-Memory (`Microsoft.AspNetCore.Mvc.Testing`) und prüfen über HTTP: Routing, Sprachpräfix, gerendertes HTML, Anmeldung.
- **Datenquellen:** Contract Tests mit gespeicherten echten Antworten (`TestData/{quelle}/*.json`). Kein Test ruft eine echte externe Quelle auf.
- **ArchitectureTests** (jede Regel mit Gegenbeispiel, das anschlagen muss), in drei Schichten:
  1. **Compiler:** Entitäten, `DbContext` und Handler sind `internal`. Ein Test prüft, dass nichts in `Tauchplaetze.Core.Data` öffentlich ist (ausser Migrationen).
  2. **Mono.Cecil:** `Tauchplaetze.Web` referenziert kein Assembly der Infrastruktur (EF Core, `Microsoft.Data.SqlClient`, `Azure.*`, NetTopologySuite). Query-Handler rufen kein `SaveChanges`, `ExecuteUpdate` oder `ExecuteDelete`, auch nicht im vom Compiler erzeugten Typ eines `async`-Handlers.
  3. **Reflection und Roslyn:** Handler liegen in `Commands/` bzw. `Queries/`. Jede Datei dort enthält genau einen passenden Handler. Offene generische Typen sind Decorators, keine Use Cases, und zählen nicht (`CommandCacheEviction`, Entscheid Marc, 02.12.2026).
  - Entscheid 17.10.2026: kein ArchUnitNET. Die Regeln oben brauchen es nicht. ArchUnitNET sieht Zugriffe in `async`-Methoden nicht zuverlässig (Erfahrung aus bau-ticker).
- **Regeltests im Code:** keine Kommentare in Method Bodies (Roslyn), `// Arrange` `// Act` `// Assert` in jeder Testmethode, gleiche Keys in allen vier `.resx`-Sätzen, Defaults im Code gleich wie in `appsettings.json`.

### Bibliotheken

| Bibliothek | Zweck |
|---|---|
| xUnit | Test-Framework und Assertions |
| Testcontainers.MsSql | echte Datenbank in Tests |
| Microsoft.AspNetCore.Mvc.Testing | Integration Tests der Fassade |
| Mono.Cecil | Architekturregeln (Assembly-Referenzen, Methodenrümpfe) |
| Microsoft.CodeAnalysis (Roslyn) | Regeltests im Code |
| bUnit | Komponenten-Tests der Fassade (sparsam) |

### Ausführen

```bash
cd src
dotnet build
dotnet test --no-build
node --test "Tauchplaetze.Web.Tests/js/*.test.mjs"
```

Rechnet ein JavaScript-Modul selbst etwas aus (`opening-hours.js`), prüfen es Tests mit `node --test`, ohne npm-Pakete. Das Modul gibt die Rechnung dafür über `module.exports` heraus.

### Build vor dem Prüfen

- Vor einem Push **sauber bauen**: `find . -maxdepth 3 -type d \( -name obj -o -name bin \) -exec rm -rf {} + && dotnet build` in `src`. Ein inkrementeller Build kann Razor-Fehler verdecken (Erfahrung aus bau-ticker, 03.10.2026).
- Aspire baut die Web-App beim Neustart nicht neu. Erst `dotnet build`, dann neu starten.
