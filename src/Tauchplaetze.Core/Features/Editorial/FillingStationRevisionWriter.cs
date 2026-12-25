using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;
using Tauchplaetze.Core.CrossCutting.Time;
using Tauchplaetze.Core.Data;
using Tauchplaetze.Core.Data.Entities;
using Tauchplaetze.Core.Features.FillingStations;
using Tauchplaetze.Core.Features.IndexNow;
using Tauchplaetze.Core.Features.Media;

namespace Tauchplaetze.Core.Features.Editorial;

/// <summary>Schreibt Versionen von Füllstationen: zuerst den Inhalt in Blob Storage, dann die Row (ADR-008). Speichert nicht selbst. Das tut der Command.</summary>
internal class FillingStationRevisionWriter(TauchplaetzeDbContext dbContext, IRevisionStore store, MediaPublisher media, TimeProvider time, IndexNowOutbox indexNow)
{
    /// <summary>Hält den Abgleich mit dem SUSV und das Anlegen der ersten Versionen auseinander.</summary>
    public const string LockName = "fillingstations";

    public FillingStation NewDraft(FillingStationContent content, string slug)
    {
        var now = time.GetUtcNow();
        var station = new FillingStation
        {
            Id = Guid.CreateVersion7(now),
            Slug = slug,
            Name = content.Name,
            Location = Point.Empty,
            Status = FillingStationStatus.Draft,
            CreatedAt = now,
            UpdatedAt = now,
        };
        FillingStationContentMapping.ApplyTo(station, content);
        dbContext.FillingStations.Add(station);
        return station;
    }

    /// <summary>Hängt eine wartende Version an. Ohne <paramref name="authorId"/> nennt <paramref name="origin"/> die Herkunft.</summary>
    public async Task<FillingStationRevision> Append(
        FillingStation station, FillingStationContent content, int? baseNumber, string? authorId, string? comment, CancellationToken ct,
        RevisionOrigin origin = RevisionOrigin.Account, bool confirmsCheck = false)
    {
        var now = time.GetUtcNow();
        var id = Guid.CreateVersion7(now);
        var json = FillingStationSnapshot.ToJson(content);
        var path = $"stations/{station.Id}/{id}.json";
        await store.Save(path, json, ct);

        var revision = new FillingStationRevision
        {
            Id = id,
            FillingStationId = station.Id,
            Number = await LatestNumber(station.Id, ct) + 1,
            BaseNumber = baseNumber,
            Status = RevisionStatus.Pending,
            SnapshotPath = path,
            SnapshotHash = DiveSiteSnapshot.HashOf(json),
            SnapshotVersion = FillingStationSnapshot.CurrentVersion,
            Comment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim(),
            AuthorId = authorId,
            CreatedAt = now,
            Origin = origin,
            ConfirmsCheck = confirmsCheck,
        };
        dbContext.FillingStationRevisions.Add(revision);
        return revision;
    }

    /// <summary>Der Inhalt und seine Fotos gehen online. Ein Entwurf wird öffentlich, eine archivierte Station bleibt archiviert.</summary>
    public async Task Approve(FillingStation station, FillingStationRevision revision, FillingStationContent content, string? reviewerId, CancellationToken ct)
    {
        content = await media.WithoutDeleted(content, ct);
        await media.Publish(RevisionSubject.FillingStation, station.Id, content.MediaList, ct);
        var now = time.GetUtcNow();
        if (IsFirstDescription(station, content))
        {
            station.FirstDescribedAt ??= now;
        }

        FillingStationContentMapping.ApplyTo(station, content);
        if (station.Status == FillingStationStatus.Draft)
        {
            station.Status = FillingStationStatus.Published;
            station.FirstPublishedAt ??= now;
        }

        station.UpdatedAt = now;
        if (revision.ConfirmsCheck && SwissTime.DayOf(revision.CreatedAt) is var day && !(station.CheckedAt > day))
        {
            station.CheckedAt = day;
        }

        RevisionFlow.Approve(revision, reviewerId, now);
        if (station.Status == FillingStationStatus.Published)
        {
            indexNow.FillingStationChanged(station.Slug);
        }
    }

    /// <summary>Ein Entwurf trägt seinen Inhalt schon vor der Freigabe, war aber noch nie öffentlich.</summary>
    private static bool IsFirstDescription(FillingStation station, FillingStationContent content) =>
        FillingStationDescriptionRule.IsDescribed(content)
        && (station.Status == FillingStationStatus.Draft || !FillingStationDescriptionRule.IsDescribed(FillingStationContentMapping.FromEntity(station)));

    /// <summary>
    /// Version 1 aus dem heutigen Stand, für Stationen aus der Zeit vor den Versionen. Ein Entwurf wartet damit auf die Bestätigung.
    /// Hat die Station schon eine Version, geschieht nichts.
    /// </summary>
    public async Task<bool> EnsureFirst(FillingStation station, CancellationToken ct)
    {
        if (await LatestNumber(station.Id, ct) > 0)
        {
            return false;
        }

        var isDraft = station.Status == FillingStationStatus.Draft;
        var revision = await Append(station, await WithPhotos(station, FillingStationContentMapping.FromEntity(station), ct), null, null, null, ct, isDraft ? RevisionOrigin.Susv : RevisionOrigin.InitialStock);
        if (!isDraft)
        {
            RevisionFlow.Approve(revision, null, time.GetUtcNow());
        }

        return true;
    }

    /// <summary>Ergänzt die Fotos der freigegebenen Version. Ohne sie verlöre eine Version aus dem heutigen Stand die Galerie.</summary>
    public async Task<FillingStationContent> WithPhotos(FillingStation station, FillingStationContent content, CancellationToken ct) => content with
    {
        Media = await dbContext.MediaItems.Where(m => m.FillingStationId == station.Id && m.SortOrder != null).OrderBy(m => m.SortOrder).Select(m => new MediaUse(m.Id, m.Section, null)).ToListAsync(ct),
        HeroMediaId = station.HeroMediaId,
    };

    /// <inheritdoc cref="MediaPublisher.TrySave"/>
    public Task<bool> TrySave(CancellationToken ct) => media.TrySave(ct);

    public async Task<FillingStationContent> Load(FillingStationRevision revision, CancellationToken ct) =>
        FillingStationSnapshot.FromJson(await store.Load(revision.SnapshotPath, ct));

    public async Task<int?> LatestApproved(Guid stationId, CancellationToken ct) =>
        await dbContext.FillingStationRevisions.Where(r => r.FillingStationId == stationId && r.Status == RevisionStatus.Approved).MaxAsync(r => (int?)r.Number, ct);

    private async Task<int> LatestNumber(Guid stationId, CancellationToken ct)
    {
        var stored = await dbContext.FillingStationRevisions.Where(r => r.FillingStationId == stationId).MaxAsync(r => (int?)r.Number, ct) ?? 0;
        var added = dbContext.FillingStationRevisions.Local.Where(r => r.FillingStationId == stationId).Select(r => r.Number).DefaultIfEmpty(0).Max();
        return Math.Max(stored, added);
    }
}
