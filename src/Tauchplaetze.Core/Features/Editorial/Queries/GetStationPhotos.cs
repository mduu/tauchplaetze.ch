using Microsoft.EntityFrameworkCore;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Data;
using Tauchplaetze.Core.Features.FillingStations;
using Tauchplaetze.Core.Features.Media;

namespace Tauchplaetze.Core.Features.Editorial.Queries;

/// <summary>Titelbild und weitere Fotos einer öffentlichen Füllstation. Ohne Station oder Fotos leer.</summary>
public record GetStationPhotosQuery(string Slug, string Culture);

public record StationPhotos(PublicPhoto? Hero, IReadOnlyList<PublicPhoto> Photos);

internal class GetStationPhotosHandler(TauchplaetzeDbContext dbContext, IMediaStore media) : IQueryHandler<GetStationPhotosQuery, StationPhotos>
{
    public async Task<StationPhotos> Handle(GetStationPhotosQuery query, CancellationToken ct = default)
    {
        var station = await dbContext.FillingStations.AsNoTracking()
            .Where(s => s.Slug == query.Slug && s.Status == FillingStationStatus.Published)
            .Select(s => new { s.Id, s.HeroMediaId })
            .SingleOrDefaultAsync(ct);
        if (station is null)
        {
            return new StationPhotos(null, []);
        }

        var photos = await dbContext.MediaItems.Where(m => m.FillingStationId == station.Id).ToPublicPhotos(media, query.Culture, ct);
        var hero = photos.FirstOrDefault(p => p.Id == station.HeroMediaId);
        return new StationPhotos(hero, [.. photos.Where(p => p != hero)]);
    }
}
