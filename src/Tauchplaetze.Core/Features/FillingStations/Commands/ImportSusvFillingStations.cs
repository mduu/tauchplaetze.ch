using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Tauchplaetze.Core.CrossCutting.Geo;
using Tauchplaetze.Core.CrossCutting.Locks;
using Tauchplaetze.Core.CrossCutting.Storage;
using Tauchplaetze.Core.CrossCutting.Text;
using Tauchplaetze.Core.CrossCutting.Time;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Data;
using Tauchplaetze.Core.Data.Entities;
using Tauchplaetze.Core.Features.FillingStations.Sources;
using Tauchplaetze.Core.Features.Forecasts;
using Tauchplaetze.Core.Features.Susv;
using Tauchplaetze.Core.Features.Susv.Sources;

namespace Tauchplaetze.Core.Features.FillingStations.Commands;

/// <summary>
/// Abgleich der Füllstationen mit dem SUSV (Story 016, «SUSV als Hauptquelle»). Läuft am <see cref="FillingStationRules.SyncDay"/>
/// und immer, solange es noch keinen Erstbestand gibt. Der erste Lauf veröffentlicht alle Einträge als Erstbestand.
/// Spätere neue Einträge bleiben verborgen, bis die Moderation sie bestätigt. Ein Wert, den die Redaktion geändert hat, bleibt.
/// </summary>
public record ImportSusvFillingStationsCommand(bool Force = false);

/// <summary>
/// <see cref="NotDue"/>: kein Tag des Abgleichs, nichts geschah. <see cref="Locked"/>: Ein anderer Lauf hielt den Lock.
/// <see cref="Failed"/>: keine brauchbare deutsche Antwort, nichts geändert.
/// </summary>
public record ImportSusvFillingStationsResult(int Stations, int New, int Removed, bool Failed = false, bool NotDue = false, bool Locked = false);

internal class ImportSusvFillingStationsHandler(
    TauchplaetzeDbContext dbContext,
    SusvClient susv,
    SwisstopoCantonClient cantons,
    IRawDataStore rawData,
    IRunLock runLock,
    IOptions<SusvOptions> options,
    TimeProvider time,
    ILogger<ImportSusvFillingStationsHandler> logger)
    : ICommandHandler<ImportSusvFillingStationsCommand, ImportSusvFillingStationsResult>
{
    public const string LockName = "fillingstations";

    private int calls;

    public async Task<ImportSusvFillingStationsResult> Handle(ImportSusvFillingStationsCommand command, CancellationToken ct = default)
    {
        var known = await dbContext.FillingStations.Include(s => s.Translations).Include(s => s.Gases).AsSplitQuery().Where(s => s.SusvId != null).ToListAsync(ct);
        var initial = known.Count == 0;
        if (!command.Force && !initial && SwissTime.Today(time).DayOfWeek != FillingStationRules.SyncDay)
        {
            return new ImportSusvFillingStationsResult(0, 0, 0, NotDue: true);
        }

        await using var acquired = await runLock.TryAcquire(LockName, ct);
        if (acquired is null)
        {
            return new ImportSusvFillingStationsResult(0, 0, 0, Locked: true);
        }

        var now = time.GetUtcNow();
        var recorder = new SourceRecorder(rawData, $"fillingstations/{now:yyyy-MM-dd}/{now:HHmm}");
        var lists = new Dictionary<string, SusvStationList?>();
        foreach (var culture in SusvRules.Cultures)
        {
            lists[culture] = await Call(() => recorder.Record(SusvClient.Source, $"fillingstations-{culture}", susv.GetFillingStations(culture, ct), ct), ct);
        }

        var german = lists["de"];
        var active = known.Where(s => s.SusvRemovedAt is null).ToList();
        if (german is null || (german.Stations.Count == 0 && active.Count > 0))
        {
            logger.LogWarning("Filling stations: SUSV list missing or empty, nothing changed");
            return new ImportSusvFillingStationsResult(0, 0, 0, Failed: true);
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
                if (translated is not null)
                {
                    SetTexts(station, culture, translated);
                }
            }
        }

        var removed = CountMissing(active, german, now);
        await LookUpCantons(recorder, known, ct);
        await dbContext.SaveChangesAsync(ct);
        return new ImportSusvFillingStationsResult(german.Stations.Count, added, removed);
    }

    private static FillingStation Create(SusvStation source, bool initial, DateTimeOffset now, HashSet<string> slugs)
    {
        var access = FillingStationRules.AccessOf(source.Tags);
        return new FillingStation
        {
            Id = Guid.NewGuid(),
            Slug = FreeSlug(Slugs.From(source.Title), slugs),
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
            SusvName = source.Title,
            SusvLocality = source.Locality,
            SusvWebsiteUrl = source.Website,
            SusvAccess = access,
            Status = initial ? FillingStationStatus.Published : FillingStationStatus.Hidden,
            IsInitialStock = initial,
            FirstPublishedAt = initial ? now : null,
            CreatedAt = now,
            UpdatedAt = now,
            Gases = [.. FillingStationRules.GasesOf(source.Tags).Select(g => new FillingStationGas { Gas = g })],
        };
    }

    /// <summary>Übernimmt einen neuen Wert des SUSV nur, wenn das Feld noch dem letzten Stand des SUSV entspricht.</summary>
    private static void Update(FillingStation station, SusvStation source, DateTimeOffset now)
    {
        var access = FillingStationRules.AccessOf(source.Tags);
        var changed = false;
        station.Name = Follow(station.Name, station.SusvName, source.Title, ref changed)!;
        station.Locality = Follow(station.Locality, station.SusvLocality, source.Locality, ref changed);
        station.WebsiteUrl = Follow(station.WebsiteUrl, station.SusvWebsiteUrl, source.Website, ref changed);
        if (station.Access == station.SusvAccess && station.Access != access)
        {
            station.Access = access;
            changed = true;
        }

        station.SusvName = source.Title;
        station.SusvLocality = source.Locality;
        station.SusvWebsiteUrl = source.Website;
        station.SusvAccess = access;
        station.SusvMissedRuns = 0;
        station.SusvRemovedAt = null;
        if (changed)
        {
            station.UpdatedAt = now;
        }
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

    private static void SetTexts(FillingStation station, string culture, SusvStation source)
    {
        var translation = station.Translations.FirstOrDefault(t => t.Culture == culture);
        if (translation is null)
        {
            translation = new FillingStationTranslation { StationId = station.Id, Culture = culture };
            station.Translations.Add(translation);
        }

        translation.SusvDescription = source.Description;
        translation.SusvDetailUrl = source.DetailUrl;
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
            }
        }

        return removed;
    }

    /// <summary>Für Stationen ohne Kanton. Scheitert der Call, bleibt der Kanton leer und der nächste Lauf fragt wieder.</summary>
    private async Task LookUpCantons(SourceRecorder recorder, List<FillingStation> stations, CancellationToken ct)
    {
        foreach (var station in stations.Where(s => s.Canton is null))
        {
            var answer = await Call(() => recorder.Record(SwisstopoCantonClient.Source, $"canton-{station.SusvId}", cantons.GetCanton(station.Location.Y, station.Location.X, ct), ct, optional: true), ct);
            station.Canton = answer?.Code;
        }
    }

    private static string FreeSlug(string slug, HashSet<string> taken)
    {
        var candidate = slug;
        for (var number = 2; !taken.Add(candidate); number++)
        {
            candidate = $"{slug}-{number}";
        }

        return candidate;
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
