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
using Tauchplaetze.Core.Features.FillingStations;
using Tauchplaetze.Core.Features.FillingStations.Sources;
using Tauchplaetze.Core.Features.Forecasts;
using Tauchplaetze.Core.Features.IndexNow;
using Tauchplaetze.Core.Features.Susv.Sources;

namespace Tauchplaetze.Core.Features.Susv.Commands;

/// <summary>
/// Abgleich der Füllstationen mit dem SUSV (Story 016, «SUSV als Hauptquelle»). Läuft am <see cref="FillingStationRules.SyncDay"/>
/// und immer, solange es noch keinen Erstbestand gibt. Der erste Lauf veröffentlicht alle Einträge als Erstbestand.
/// Spätere neue Einträge bleiben verborgen, bis die Moderation sie bestätigt. Ein Wert, den die Redaktion geändert hat, bleibt.
/// </summary>
public record ImportSusvFillingStationsCommand(bool Force = false);

/// <summary>
/// <see cref="NotDue"/>: kein Tag des Abgleichs, nichts geschah. <see cref="Locked"/>: Ein anderer Lauf hielt den Lock.
/// <see cref="Failed"/>: keine brauchbare deutsche Antwort, nichts geändert. <see cref="Unreadable"/>: Einträge des SUSV, die sich nicht lesen liessen.
/// <see cref="MissingCultures"/>: Sprachen ohne Antwort. Der Abgleich bleibt dann fällig und läuft am nächsten Tag erneut.
/// </summary>
public record ImportSusvFillingStationsResult(int Stations, int New, int Removed, bool Failed = false, bool NotDue = false, bool Locked = false, int Unreadable = 0, IReadOnlyList<string>? MissingCultures = null) : IPublicChange
{
    /// <inheritdoc />
    public bool ChangedPublicPages => !(Failed || NotDue || Locked);
}

internal class ImportSusvFillingStationsHandler(
    TauchplaetzeDbContext dbContext,
    SusvClient susv,
    SwisstopoCantonClient cantons,
    IRawDataStore rawData,
    IRunLock runLock,
    IndexNowOutbox indexNow,
    IOptions<SusvOptions> options,
    TimeProvider time,
    ILogger<ImportSusvFillingStationsHandler> logger)
    : ICommandHandler<ImportSusvFillingStationsCommand, ImportSusvFillingStationsResult>
{
    public const string LockName = "fillingstations";

    private int calls;

    public async Task<ImportSusvFillingStationsResult> Handle(ImportSusvFillingStationsCommand command, CancellationToken ct = default)
    {
        await using var acquired = await runLock.TryAcquire(LockName, ct);
        if (acquired is null)
        {
            return new ImportSusvFillingStationsResult(0, 0, 0, Locked: true);
        }

        var known = await dbContext.FillingStations.Include(s => s.Translations).Include(s => s.Gases).AsSplitQuery().Where(s => s.SusvId != null).ToListAsync(ct);
        var initial = known.Count == 0;
        var lastSync = known.Max(s => s.SusvSyncedAt) is { } synced ? SwissTime.DayOf(synced) : (DateOnly?)null;
        if (!command.Force && !initial && !FillingStationRules.IsSyncDue(lastSync, SwissTime.Today(time)))
        {
            return new ImportSusvFillingStationsResult(0, 0, 0, NotDue: true);
        }

        var now = time.GetUtcNow();
        var recorder = new SourceRecorder(rawData, $"fillingstations/{now:yyyy-MM-dd}/{now:HHmm}");
        var lists = new Dictionary<string, SusvStationList?>();
        foreach (var culture in SusvRules.Cultures)
        {
            lists[culture] = await Call(() => recorder.Record(SusvClient.Source, $"fillingstations-{culture}", susv.GetMap(culture, FillingStationRules.SusvFilter, SusvStationList.Parse, ct), ct), ct);
        }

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

        var syncedBefore = known.ToDictionary(s => s.Id, s => s.SusvSyncedAt);
        var slugs = (await dbContext.FillingStations.Select(s => s.Slug).ToListAsync(ct)).ToHashSet(StringComparer.Ordinal);
        var added = 0;
        foreach (var source in german.Stations)
        {
            var station = known.FirstOrDefault(s => s.SusvId == source.Id);
            if (station is null)
            {
                station = Create(source, initial, now, slugs);
                dbContext.FillingStations.Add(station);
                known.Add(station);
                added++;
            }
            else
            {
                Update(station, source, now);
            }

            foreach (var culture in SusvRules.Cultures)
            {
                var translated = culture == "de" ? source : lists[culture]?.Stations.FirstOrDefault(s => s.Id == source.Id);
                if (translated is not null && SetTexts(station, culture, translated))
                {
                    station.UpdatedAt = now;
                }
            }
        }

        var missing = SusvRules.Cultures.Where(c => lists[c] is null).ToList();
        var removed = 0;
        if (missing.Count > 0)
        {
            logger.LogWarning("Filling stations: SUSV list missing for {Cultures}, sync stays due", string.Join(", ", missing));
            KeepDue(known, syncedBefore, now);
        }
        else
        {
            removed = CountMissing(active, german, now);
        }

        await dbContext.SaveChangesAsync(ct);
        await LookUpCantons(recorder, [.. known.Where(s => s.Canton is null && s.SusvRemovedAt is null)], now, ct);
        await dbContext.SaveChangesAsync(ct);
        AnnounceChanged(known, now);
        return new ImportSusvFillingStationsResult(german.Stations.Count, added, removed, Unreadable: german.Skipped, MissingCultures: missing);
    }

    private static void KeepDue(IEnumerable<FillingStation> stations, Dictionary<Guid, DateTimeOffset?> syncedBefore, DateTimeOffset now)
    {
        foreach (var station in stations.Where(s => s.SusvSyncedAt == now))
        {
            station.SusvSyncedAt = syncedBefore.GetValueOrDefault(station.Id);
        }
    }

    private void AnnounceChanged(IEnumerable<FillingStation> stations, DateTimeOffset now)
    {
        foreach (var station in stations.Where(s => s.Status == FillingStationStatus.Published && s.UpdatedAt == now))
        {
            indexNow.FillingStationChanged(station.Slug);
        }
    }

    private static FillingStation Create(SusvStation source, bool initial, DateTimeOffset now, HashSet<string> slugs)
    {
        var access = FillingStationRules.AccessOf(source.Tags);
        var station = new FillingStation
        {
            Id = Guid.NewGuid(),
            Slug = FillingStationRules.FreeSlug(FillingStationRules.SlugOf(source.Title, source.Id), slugs),
            Name = source.Title,
            Operator = FillingStationRules.OperatorOf(source.Tags),
            HasOutdoorFilling = FillingStationRules.MentionsOutdoorFilling(source.Description),
            Access = access,
            Location = GeoPoints.Create(source.Latitude, source.Longitude),
            PostalCode = source.PostalCode,
            Locality = source.Locality,
            WebsiteUrl = source.Website,
            Phone = source.Phone,
            SusvId = source.Id,
            Status = initial ? FillingStationStatus.Published : FillingStationStatus.Hidden,
            IsInitialStock = initial,
            FirstPublishedAt = initial ? now : null,
            CreatedAt = now,
            UpdatedAt = now,
            Gases = [.. FillingStationRules.GasesOf(source.Tags).Select(g => new FillingStationGas { Gas = g })],
        };
        RememberSource(station, source, now);
        return station;
    }

    /// <summary>Übernimmt einen neuen Wert des SUSV nur, wenn das Feld noch dem letzten Stand des SUSV entspricht.</summary>
    private static void Update(FillingStation station, SusvStation source, DateTimeOffset now)
    {
        var changed = false;
        station.Name = Follow(station.Name, station.SusvName, source.Title, ref changed)!;
        station.Locality = Follow(station.Locality, station.SusvLocality, source.Locality, ref changed);
        station.WebsiteUrl = Follow(station.WebsiteUrl, station.SusvWebsiteUrl, source.Website, ref changed);
        station.PostalCode = Follow(station.PostalCode, station.SusvPostalCode, source.PostalCode, ref changed);
        station.Phone = Follow(station.Phone, station.SusvPhone, source.Phone, ref changed);
        station.Access = Follow(station.Access, station.SusvAccess, FillingStationRules.AccessOf(source.Tags), ref changed);
        station.Operator = Follow(station.Operator, station.SusvOperator, FillingStationRules.OperatorOf(source.Tags), ref changed);
        station.HasOutdoorFilling = Follow(station.HasOutdoorFilling, station.SusvOutdoorFilling, FillingStationRules.MentionsOutdoorFilling(source.Description), ref changed);
        FollowNitrox(station, source, ref changed);
        FollowLocation(station, source, ref changed);

        RememberSource(station, source, now);
        station.SusvMissedRuns = 0;
        station.SusvRemovedAt = null;
        if (changed)
        {
            station.UpdatedAt = now;
        }
    }

    private static void RememberSource(FillingStation station, SusvStation source, DateTimeOffset now)
    {
        station.SusvSyncedAt = now;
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

    private static string? Follow(string? current, string? lastFromSource, string? fromSource, ref bool changed)
    {
        if (current != lastFromSource || current == fromSource)
        {
            return current;
        }

        changed = true;
        return fromSource;
    }

    private static T Follow<T>(T current, T? lastFromSource, T fromSource, ref bool changed)
        where T : struct
    {
        if (!Equals(current, lastFromSource) || Equals(current, fromSource))
        {
            return current;
        }

        changed = true;
        return fromSource;
    }

    private static void FollowNitrox(FillingStation station, SusvStation source, ref bool changed)
    {
        var hasNitrox = station.Gases.Any(g => g.Gas == FillingGas.Nitrox);
        var nitrox = Follow(hasNitrox, station.SusvNitrox, FillingStationRules.GasesOf(source.Tags).Contains(FillingGas.Nitrox), ref changed);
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
    private static void FollowLocation(FillingStation station, SusvStation source, ref bool changed)
    {
        var last = station.SusvLocation;
        var isLast = last is not null && SamePoint(last, station.Location);
        var moved = FillingStationRules.Coordinate(station.Location.X) != source.Longitude || FillingStationRules.Coordinate(station.Location.Y) != source.Latitude;
        if (isLast && moved)
        {
            station.Location = GeoPoints.Create(source.Latitude, source.Longitude);
            station.Canton = null;
            changed = true;
        }
    }

    private static bool SamePoint(Point a, Point b) =>
        FillingStationRules.Coordinate(a.X) == FillingStationRules.Coordinate(b.X) && FillingStationRules.Coordinate(a.Y) == FillingStationRules.Coordinate(b.Y);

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
    private int CountMissing(List<FillingStation> active, SusvStationList german, DateTimeOffset now)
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
        }

        return removed;
    }

    /// <summary>
    /// Für Stationen ohne Kanton, nach dem Speichern der Stationen: Der Kanton ist optional. Scheitert der Call, bleibt er leer, und der nächste Abgleich fragt wieder.
    /// Eine Station knapp ausserhalb der Schweiz bekommt nie einen Kanton und kostet so einen Call pro Abgleich. Das sind wenige.
    /// </summary>
    private async Task LookUpCantons(SourceRecorder recorder, List<FillingStation> stations, DateTimeOffset now, CancellationToken ct)
    {
        foreach (var station in stations)
        {
            var answer = await Call(() => recorder.Record(SwisstopoCantonClient.Source, $"canton-{station.SusvId}", cantons.GetCanton(station.Location.Y, station.Location.X, ct), ct, optional: true), ct);
            if (answer?.Code is { } code)
            {
                station.Canton = code;
                station.UpdatedAt = now;
            }
            else
            {
                logger.LogWarning("Filling stations: no canton for {Slug} (SUSV {SusvId}), call failed or outside Switzerland", station.Slug, station.SusvId);
            }
        }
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
