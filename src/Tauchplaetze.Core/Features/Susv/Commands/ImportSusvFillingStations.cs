using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NetTopologySuite.Geometries;
using Tauchplaetze.Core.CrossCutting.Geo;
using Tauchplaetze.Core.CrossCutting.Locks;
using Tauchplaetze.Core.CrossCutting.Storage;
using Tauchplaetze.Core.CrossCutting.Time;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Data;
using Tauchplaetze.Core.Data.Entities;
using Tauchplaetze.Core.Features.Editorial;
using Tauchplaetze.Core.Features.FillingStations;
using Tauchplaetze.Core.Features.Forecasts;
using Tauchplaetze.Core.Features.IndexNow;
using Tauchplaetze.Core.Features.Susv.Sources;

namespace Tauchplaetze.Core.Features.Susv.Commands;

/// <summary>
/// Abgleich der Füllstationen mit dem SUSV (Story 016, «SUSV als Hauptquelle»). Läuft am <see cref="FillingStationRules.SyncDay"/>
/// und immer, solange es noch keinen Erstbestand gibt. Der erste Lauf veröffentlicht alle Einträge als Erstbestand.
/// Spätere neue Einträge warten als Entwurf auf die Moderation. Ein Wert, den die Redaktion geändert hat, bleibt.
/// Jede Änderung am Inhalt ergibt eine Version mit der Herkunft «SUSV».
/// </summary>
public record ImportSusvFillingStationsCommand(bool Force = false);

/// <summary>
/// <see cref="NotDue"/>: kein Tag des Abgleichs, nichts geschah. <see cref="Locked"/>: Ein anderer Lauf hielt den Lock.
/// <see cref="Failed"/>: keine brauchbare deutsche Antwort, nichts geändert. <see cref="Unreadable"/>: Einträge des SUSV, die sich nicht lesen liessen.
/// <see cref="MissingCultures"/>: Sprachen ohne Antwort. Der Abgleich bleibt dann fällig und läuft am nächsten Tag erneut.
/// <see cref="Cantons"/>: Stationen, die den Kanton von swisstopo bekamen, auch an Tagen ohne Abgleich.
/// </summary>
public record ImportSusvFillingStationsResult(int Stations, int New, int Removed, bool Failed = false, bool NotDue = false, bool Locked = false, int Unreadable = 0, IReadOnlyList<string>? MissingCultures = null, int Cantons = 0) : IPublicChange
{
    /// <inheritdoc />
    public bool ChangedPublicPages => Cantons > 0 || !(Failed || NotDue || Locked);
}

internal class ImportSusvFillingStationsHandler(
    TauchplaetzeDbContext dbContext,
    SusvClient susv,
    SwisstopoCantonClient cantons,
    FillingStationRevisionWriter revisions,
    SusvNotifications notifications,
    IRawDataStore rawData,
    IRunLock runLock,
    IndexNowOutbox indexNow,
    IOptions<SusvOptions> options,
    TimeProvider time,
    ILogger<ImportSusvFillingStationsHandler> logger)
    : ICommandHandler<ImportSusvFillingStationsCommand, ImportSusvFillingStationsResult>
{
    private int calls;

    public async Task<ImportSusvFillingStationsResult> Handle(ImportSusvFillingStationsCommand command, CancellationToken ct = default)
    {
        await using var acquired = await runLock.TryAcquire(FillingStationRevisionWriter.LockName, ct);
        if (acquired is null)
        {
            return new ImportSusvFillingStationsResult(0, 0, 0, Locked: true);
        }

        var now = time.GetUtcNow();
        var recorder = new SourceRecorder(rawData, $"fillingstations/{now:yyyy-MM-dd}/{now:HHmm}");
        var fromSusv = dbContext.FillingStations.Where(s => s.SusvId != null);
        var initial = !await fromSusv.AnyAsync(ct);
        var lastSyncedAt = await fromSusv.MaxAsync(s => s.SusvSyncedAt, ct);
        var lastSync = lastSyncedAt is { } synced ? SwissTime.DayOf(synced) : (DateOnly?)null;
        if (!command.Force && !initial && !FillingStationRules.IsSyncDue(lastSync, SwissTime.Today(time)))
        {
            return new ImportSusvFillingStationsResult(0, 0, 0, NotDue: true, Cantons: await LookUpCantons(recorder, now, ct));
        }

        var lists = new Dictionary<string, SusvStationList?>();
        foreach (var culture in SusvRules.Cultures)
        {
            lists[culture] = await Call(() => recorder.Record(SusvClient.Source, $"fillingstations-{culture}", susv.GetMap(culture, FillingStationRules.SusvFilter, SusvStationList.Parse, ct), ct), ct);
        }

        var known = await dbContext.FillingStations.WithContent().Where(s => s.SusvId != null).ToListAsync(ct);
        var german = lists["de"];
        var active = known.Where(s => s.SusvRemovedAt is null).ToList();
        if (german is null || (german.Stations.Count == 0 && active.Count > 0) || (initial && german.Stations.Count < FillingStationRules.MinInitialStations))
        {
            logger.LogWarning("Filling stations: SUSV list missing, empty or too short for the initial stock ({Count}), nothing changed", german?.Stations.Count);
            return new ImportSusvFillingStationsResult(0, 0, 0, Failed: true, Unreadable: german?.Skipped ?? 0);
        }

        if (german.Skipped > 0)
        {
            logger.LogWarning("Filling stations: {Skipped} SUSV entries unreadable", german.Skipped);
        }

        var missing = SusvRules.Cultures.Where(c => lists[c] is null).ToList();
        if (missing.Count > 0)
        {
            logger.LogWarning("Filling stations: SUSV list missing for {Cultures}, sync stays due", string.Join(", ", missing));
        }

        var slugs = (await dbContext.FillingStations.Select(s => s.Slug).ToListAsync(ct)).ToHashSet(StringComparer.Ordinal);
        var added = 0;
        foreach (var source in german.Stations)
        {
            var station = known.FirstOrDefault(s => s.SusvId == source.Id);
            if (station is null)
            {
                station = Create(source, initial, now, slugs);
                dbContext.FillingStations.Add(station);
                SetTexts(station, source, lists);
                RememberSource(station, source);
                await revisions.EnsureFirst(station, ct);
                added += initial || await Save(station, ct) ? 1 : 0;
            }
            else
            {
                await Sync(station, source, lists, now, ct);
            }
        }

        if (initial)
        {
            await dbContext.SaveChangesAsync(ct);
        }

        var removed = 0;
        if (missing.Count == 0)
        {
            removed = await CountMissing(active, german, now, ct);
            await NotifyModeration(lastSyncedAt ?? DateTimeOffset.MinValue, ct);
            await MarkSynced(german, now, ct);
        }

        dbContext.ChangeTracker.Clear();
        var filled = await LookUpCantons(recorder, now, ct);
        await AnnounceChanged(now, ct);
        return new ImportSusvFillingStationsResult(german.Stations.Count, added, removed, Unreadable: german.Skipped, MissingCultures: missing, Cantons: filled);
    }

    /// <summary>Erst nach allen Stationen und der Mail: Bricht der Lauf vorher ab, bleibt der Abgleich fällig, und der nächste Tag holt den Rest nach.</summary>
    private async Task MarkSynced(SusvStationList german, DateTimeOffset now, CancellationToken ct)
    {
        var delivered = german.Stations.Select(s => (int?)s.Id).ToList();
        await dbContext.FillingStations.Where(s => delivered.Contains(s.SusvId)).ExecuteUpdateAsync(s => s.SetProperty(x => x.SusvSyncedAt, now), ct);
    }

    /// <summary>Aus dem gespeicherten Stand seit dem letzten ganzen Abgleich. So fehlt auch nach einem abgebrochenen Lauf keine Station in der Mail.</summary>
    private async Task NotifyModeration(DateTimeOffset since, CancellationToken ct)
    {
        var fromSusv = dbContext.FillingStations.Where(s => s.SusvId != null);
        var waiting = await fromSusv.Where(s => s.Status == FillingStationStatus.Draft && s.CreatedAt > since).Select(s => s.Name).ToListAsync(ct);
        var removed = await fromSusv.Where(s => s.Status == FillingStationStatus.Published && s.SusvRemovedAt > since).Select(s => s.Name).ToListAsync(ct);
        await notifications.StationsChanged(waiting, removed, ct);
    }

    /// <summary>Speichert jede Station für sich: Hat die Moderation sie gleichzeitig geändert, fällt nur sie aus. Der nächste Abgleich holt sie nach.</summary>
    private async Task<bool> Save(FillingStation station, CancellationToken ct)
    {
        if (await dbContext.TrySave(ct))
        {
            return true;
        }

        logger.LogWarning("Filling stations: {Slug} (SUSV {SusvId}) changed at the same time, skipped until the next sync", station.Slug, station.SusvId);
        foreach (var entry in dbContext.ChangeTracker.Entries().Where(e => e.State != EntityState.Unchanged).ToList())
        {
            entry.State = EntityState.Detached;
        }

        return false;
    }

    /// <summary>Ein abgelehnter Eintrag bleibt, wie er ist: Ohne die Moderation gibt es für ihn keine neue Version.</summary>
    private async Task Sync(FillingStation station, SusvStation source, Dictionary<string, SusvStationList?> lists, DateTimeOffset now, CancellationToken ct)
    {
        if (await revisions.EnsureFirst(station, ct))
        {
            await Save(station, ct);
        }

        if (station.Status == FillingStationStatus.Archived && await revisions.LatestApproved(station.Id, ct) is null)
        {
            return;
        }

        var before = FillingStationContentMapping.FromEntity(station);
        Update(station, source);
        RememberSource(station, source);
        if (SetTexts(station, source, lists))
        {
            station.UpdatedAt = now;
        }

        var after = FillingStationContentMapping.FromEntity(station);
        if (!FillingStationSnapshot.ToJson(after).AsSpan().SequenceEqual(FillingStationSnapshot.ToJson(before)))
        {
            await AppendVersion(station, after, now, ct);
        }

        await Save(station, ct);
    }

    /// <summary>Bei einem Entwurf ersetzt die neue Version die wartende. Sonst ist sie sofort freigegeben.</summary>
    private async Task AppendVersion(FillingStation station, FillingStationContent content, DateTimeOffset now, CancellationToken ct)
    {
        station.UpdatedAt = now;
        if (station.Status == FillingStationStatus.Draft)
        {
            foreach (var waiting in await dbContext.FillingStationRevisions
                         .Where(r => r.FillingStationId == station.Id && r.Status == RevisionStatus.Pending && r.Origin == RevisionOrigin.Susv).ToListAsync(ct))
            {
                waiting.Status = RevisionStatus.Withdrawn;
            }
        }

        var revision = await revisions.Append(station, await revisions.WithPhotos(station, content, ct), await revisions.LatestApproved(station.Id, ct), null, null, ct, RevisionOrigin.Susv);
        if (station.Status != FillingStationStatus.Draft)
        {
            RevisionFlow.Approve(revision, null, now);
        }
    }

    private async Task AnnounceChanged(DateTimeOffset now, CancellationToken ct)
    {
        foreach (var slug in await dbContext.FillingStations.Where(s => s.Status == FillingStationStatus.Published && s.UpdatedAt == now).Select(s => s.Slug).ToListAsync(ct))
        {
            indexNow.FillingStationChanged(slug);
        }
    }

    private static FillingStation Create(SusvStation source, bool initial, DateTimeOffset now, HashSet<string> slugs)
    {
        return new FillingStation
        {
            Id = Guid.NewGuid(),
            Slug = FillingStationRules.FreeSlug(FillingStationRules.SlugOf(source.Title, source.Id), slugs),
            Name = source.Title,
            Operator = FillingStationRules.OperatorOf(source.Tags),
            HasOutdoorFilling = FillingStationRules.MentionsOutdoorFilling(source.Description),
            Access = FillingStationRules.AccessOf(source.Tags),
            Location = GeoPoints.Create(source.Latitude, source.Longitude),
            PostalCode = source.PostalCode,
            Locality = source.Locality,
            WebsiteUrl = source.Website,
            Phone = source.Phone,
            SusvId = source.Id,
            Status = initial ? FillingStationStatus.Published : FillingStationStatus.Draft,
            IsInitialStock = initial,
            FirstPublishedAt = initial ? now : null,
            CreatedAt = now,
            UpdatedAt = now,
            Gases = [.. FillingStationRules.GasesOf(source.Tags).Select(g => new FillingStationGas { Gas = g })],
        };
    }

    /// <summary>Übernimmt einen neuen Wert des SUSV nur, wenn das Feld noch dem letzten Stand des SUSV entspricht.</summary>
    private static void Update(FillingStation station, SusvStation source)
    {
        station.Name = Follow(station.Name, station.SusvName, source.Title)!;
        station.Locality = Follow(station.Locality, station.SusvLocality, source.Locality);
        station.WebsiteUrl = Follow(station.WebsiteUrl, station.SusvWebsiteUrl, source.Website);
        station.PostalCode = Follow(station.PostalCode, station.SusvPostalCode, source.PostalCode);
        station.Phone = Follow(station.Phone, station.SusvPhone, source.Phone);
        station.Access = Follow(station.Access, station.SusvAccess, FillingStationRules.AccessOf(source.Tags));
        station.Operator = Follow(station.Operator, station.SusvOperator, FillingStationRules.OperatorOf(source.Tags));
        station.HasOutdoorFilling = Follow(station.HasOutdoorFilling, station.SusvOutdoorFilling, FillingStationRules.MentionsOutdoorFilling(source.Description));
        FollowNitrox(station, source);
        FollowLocation(station, source);
        station.SusvMissedRuns = 0;
        station.SusvRemovedAt = null;
    }

    private static void RememberSource(FillingStation station, SusvStation source)
    {
        station.SusvName = source.Title;
        station.SusvLocality = source.Locality;
        station.SusvWebsiteUrl = source.Website;
        station.SusvPostalCode = source.PostalCode;
        station.SusvPhone = source.Phone;
        station.SusvAccess = FillingStationRules.AccessOf(source.Tags);
        station.SusvOperator = FillingStationRules.OperatorOf(source.Tags);
        station.SusvOutdoorFilling = FillingStationRules.MentionsOutdoorFilling(source.Description);
        station.SusvNitrox = FillingStationRules.GasesOf(source.Tags).Contains(FillingGas.Nitrox);
        station.SusvLocation = GeoPoints.Create(source.Latitude, source.Longitude);
    }

    private static string? Follow(string? current, string? lastFromSource, string? fromSource) => current == lastFromSource ? fromSource : current;

    private static T Follow<T>(T current, T? lastFromSource, T fromSource)
        where T : struct => Equals(current, lastFromSource) ? fromSource : current;

    private static void FollowNitrox(FillingStation station, SusvStation source)
    {
        var hasNitrox = station.Gases.Any(g => g.Gas == FillingGas.Nitrox);
        var nitrox = Follow(hasNitrox, station.SusvNitrox, FillingStationRules.GasesOf(source.Tags).Contains(FillingGas.Nitrox));
        if (nitrox && !hasNitrox)
        {
            station.Gases.Add(new FillingStationGas { StationId = station.Id, Gas = FillingGas.Nitrox });
        }
        else if (!nitrox && hasNitrox)
        {
            station.Gases.RemoveAll(g => g.Gas == FillingGas.Nitrox && g.Price is null);
        }
    }

    /// <summary>Eine neue Koordinate kann in einem anderen Kanton liegen: Der Kanton wird leer, bis swisstopo antwortet.</summary>
    private static void FollowLocation(FillingStation station, SusvStation source)
    {
        var last = station.SusvLocation;
        var isLast = last is not null && SamePoint(last, station.Location);
        var moved = FillingStationRules.Coordinate(station.Location.X) != source.Longitude || FillingStationRules.Coordinate(station.Location.Y) != source.Latitude;
        if (isLast && moved)
        {
            station.Location = GeoPoints.Create(source.Latitude, source.Longitude);
            station.Canton = null;
        }
    }

    private static bool SamePoint(Point a, Point b) =>
        FillingStationRules.Coordinate(a.X) == FillingStationRules.Coordinate(b.X) && FillingStationRules.Coordinate(a.Y) == FillingStationRules.Coordinate(b.Y);

    private static bool SetTexts(FillingStation station, SusvStation german, Dictionary<string, SusvStationList?> lists)
    {
        var changed = false;
        foreach (var culture in SusvRules.Cultures)
        {
            var source = culture == "de" ? german : lists[culture]?.Stations.FirstOrDefault(s => s.Id == german.Id);
            changed |= source is not null && SetTexts(station, culture, source);
        }

        return changed;
    }

    /// <summary><c>true</c>: Ein Text hat sich geändert.</summary>
    private static bool SetTexts(FillingStation station, string culture, SusvStation source)
    {
        var translation = station.Translations.FirstOrDefault(t => t.Culture == culture);
        if (translation is null)
        {
            translation = new FillingStationTranslation { StationId = station.Id, Culture = culture };
            station.Translations.Add(translation);
        }

        var description = FillingStationRules.ReadableSusvText(source.Description);
        var changed = translation.SusvDescription != description || translation.SusvDetailUrl != source.DetailUrl;
        translation.SusvDescription = description;
        translation.SusvDetailUrl = source.DetailUrl;
        return changed;
    }

    /// <summary>Wie bei den übrigen Einträgen des SUSV: entfernt erst nach zwei Läufen ohne den Eintrag, nie bei einer verdächtig kurzen Liste.</summary>
    private async Task<int> CountMissing(List<FillingStation> active, SusvStationList german, DateTimeOffset now, CancellationToken ct)
    {
        var delivered = german.Stations.Select(s => s.Id).ToHashSet();
        var missing = active.Where(s => !delivered.Contains(s.SusvId!.Value)).ToList();
        if (!SusvRules.MayCountMissing(active.Count, delivered.Count, missing.Count))
        {
            logger.LogWarning("Filling stations: SUSV lacks {Missing} of {Known} stations, nothing counted as missing", missing.Count, active.Count);
            return 0;
        }

        var removed = 0;
        foreach (var station in missing)
        {
            station.SusvMissedRuns++;
            if (station.SusvMissedRuns >= SusvRules.MissedRunsUntilRemoved)
            {
                station.SusvRemovedAt = now;
                removed++;
                logger.LogWarning("Filling stations: {Slug} (SUSV {SusvId}) removed at SUSV, still {Status}", station.Slug, station.SusvId, station.Status);
            }

            await Save(station, ct);
        }

        return removed;
    }

    /// <summary>
    /// Für Stationen ohne Kanton, auch für vorgeschlagene und verschobene: Der Kanton ist optional. Scheitert der Call, bleibt er leer, und der nächste Lauf fragt wieder.
    /// Eine Station knapp ausserhalb der Schweiz bekommt nie einen Kanton und kostet so einen Call pro Lauf. Das sind wenige.
    /// </summary>
    private async Task<int> LookUpCantons(SourceRecorder recorder, DateTimeOffset now, CancellationToken ct)
    {
        var filled = 0;
        var stations = await dbContext.FillingStations.Where(s => s.Canton == null && s.SusvRemovedAt == null && s.Status != FillingStationStatus.Archived).ToListAsync(ct);
        foreach (var station in stations)
        {
            var answer = await Call(() => recorder.Record(SwisstopoCantonClient.Source, $"canton-{station.Slug}", cantons.GetCanton(station.Location.Y, station.Location.X, ct), ct, optional: true), ct);
            if (answer?.Code is not { } code)
            {
                logger.LogWarning("Filling stations: no canton for {Slug}, call failed or outside Switzerland", station.Slug);
                continue;
            }

            station.Canton = code;
            station.UpdatedAt = now;
            filled += await Save(station, ct) ? 1 : 0;
        }

        return filled;
    }

    private async Task<T?> Call<T>(Func<Task<T?>> call, CancellationToken ct)
        where T : class
    {
        if (calls++ > 0)
        {
            await Task.Delay(options.Value.CallInterval, time, ct);
        }

        return await call();
    }
}
