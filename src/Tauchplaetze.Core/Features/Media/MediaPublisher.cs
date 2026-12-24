using Microsoft.EntityFrameworkCore;
using Tauchplaetze.Core.Data;
using Tauchplaetze.Core.Features.Editorial;

namespace Tauchplaetze.Core.Features.Media;

/// <summary>
/// Macht die Fotos einer freigegebenen Version öffentlich und übernimmt ihre Zuordnung (`cms.md`, «Medien»).
/// Ein Foto, das schon öffentlich ist, wird nicht nochmals kopiert. Fotos, die die Version nicht verwendet, verlieren ihren Platz in der Galerie.
/// </summary>
internal class MediaPublisher(TauchplaetzeDbContext dbContext, IMediaStore store)
{
    private readonly List<Guid> copied = [];

    /// <summary>
    /// Der Inhalt ohne Fotos, die es nicht mehr gibt (gelöscht). Ein Titelbild, das fehlt, fällt weg.
    /// So lässt sich auch eine alte Version mit gelöschten Fotos freigeben oder wiederherstellen.
    /// </summary>
    public async Task<DiveSiteContent> WithoutDeleted(DiveSiteContent content, CancellationToken ct)
    {
        var (media, hero) = await Existing(new MediaSelection(content.MediaList, content.HeroMediaId), ct);
        return content with { Media = media, HeroMediaId = hero };
    }

    /// <inheritdoc cref="WithoutDeleted(DiveSiteContent, CancellationToken)"/>
    public async Task<FillingStationContent> WithoutDeleted(FillingStationContent content, CancellationToken ct)
    {
        var (media, hero) = await Existing(new MediaSelection(content.MediaList, content.HeroMediaId), ct);
        return content with { Media = media, HeroMediaId = hero };
    }

    /// <summary>
    /// Ein Foto gehört nicht zu diesem Platz oder dieser Station. Mitwirkende verwenden nur öffentliche oder eigene Fotos (`cms.md`, «Medien»).
    /// </summary>
    public async Task<bool> UsesForbidden(RevisionSubject subject, Guid subjectId, IReadOnlyList<MediaUse> uses, string editorId, bool isModerator, CancellationToken ct)
    {
        var ids = uses.Select(m => m.MediaId).ToList();
        var allowed = await dbContext.MediaItems.Of(subject, subjectId)
            .CountAsync(m => ids.Contains(m.Id) && (isModerator || m.IsPublic || m.UploadedBy == editorId), ct);
        return allowed != ids.Distinct().Count();
    }

    /// <summary>Speichert die Freigabe. Bei einem Konflikt (<c>false</c>) verschwinden die eben kopierten Fotos wieder, ausser ein anderer Entscheid hat sie veröffentlicht.</summary>
    public async Task<bool> TrySave(CancellationToken ct)
    {
        if (await dbContext.TrySave(ct))
        {
            return true;
        }

        var published = await dbContext.MediaItems.AsNoTracking().Where(m => copied.Contains(m.Id) && m.IsPublic).Select(m => m.Id).ToListAsync(ct);
        foreach (var id in copied.Except(published))
        {
            await store.DeletePublic(id, ct);
        }

        return false;
    }

    private async Task<MediaSelection> Existing(MediaSelection selection, CancellationToken ct)
    {
        var ids = selection.MediaList.Select(m => m.MediaId).ToList();
        var existing = await dbContext.MediaItems.Where(m => ids.Contains(m.Id)).Select(m => m.Id).ToListAsync(ct);
        return new MediaSelection(
            [.. selection.MediaList.Where(m => existing.Contains(m.MediaId))],
            selection.HeroMediaId is { } hero && existing.Contains(hero) ? hero : null);
    }

    public async Task Publish(RevisionSubject subject, Guid subjectId, IReadOnlyList<MediaUse> uses, CancellationToken ct)
    {
        var items = await dbContext.MediaItems.Of(subject, subjectId).ToListAsync(ct);
        var positions = uses.Select((use, index) => (use, index)).ToDictionary(u => u.use.MediaId);

        foreach (var item in items)
        {
            if (!positions.TryGetValue(item.Id, out var position))
            {
                item.SortOrder = null;
                continue;
            }

            if (!item.IsPublic)
            {
                await store.Publish(item.Id, [.. MediaFiles.WidthsFor(item.Width).Select(MediaFiles.Rendition)], ct);
                copied.Add(item.Id);
                item.IsPublic = true;
            }

            item.Section = position.use.Section;
            item.EntryPointId = position.use.EntryPointId;
            item.SortOrder = position.index;
        }
    }
}
