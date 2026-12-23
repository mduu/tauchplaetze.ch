using Microsoft.EntityFrameworkCore;
using Tauchplaetze.Core.Data.Entities;

namespace Tauchplaetze.Core.Features.Media;

internal static class PublicPhotos
{
    /// <summary>Die Fotos der freigegebenen Version in ihrer Reihenfolge, Texte in der Sprache der Seite, sonst auf Deutsch.</summary>
    public static async Task<IReadOnlyList<PublicPhoto>> ToPublicPhotos(this IQueryable<MediaItem> ofSubject, IMediaStore media, string culture, CancellationToken ct)
    {
        var items = await ofSubject
            .AsNoTracking()
            .Include(m => m.Translations)
            .Where(m => m.IsPublic && m.SortOrder != null)
            .OrderBy(m => m.SortOrder)
            .ToListAsync(ct);

        return [.. items.Select(m =>
        {
            var text = m.Translations.FirstOrDefault(t => t.Culture == culture);
            var german = m.Translations.FirstOrDefault(t => t.Culture == "de");
            return new PublicPhoto(
                m.Id, m.Section, m.EntryPointId, m.Width, m.Height, m.Depth, m.Photographer, m.PhotographerUrl,
                text?.Caption ?? german?.Caption,
                text?.AltText ?? german?.AltText,
                [.. MediaFiles.WidthsFor(m.Width).Select(w => new MediaRendition(w, media.PublicUri(m.Id, MediaFiles.Rendition(w)).ToString()))]);
        })];
    }
}
