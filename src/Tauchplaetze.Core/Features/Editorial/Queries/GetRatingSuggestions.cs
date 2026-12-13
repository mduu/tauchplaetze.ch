using Microsoft.EntityFrameworkCore;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Data;
using Tauchplaetze.Core.Features.DiveSites;
using Tauchplaetze.Core.Features.Terrain;
using Tauchplaetze.Core.Features.WaterBodies;

namespace Tauchplaetze.Core.Features.Editorial.Queries;

/// <summary>Vorschläge für die leeren Bewertungen aller öffentlichen Plätze (Story 015), sortiert nach Gewässer und Name.</summary>
public record GetRatingSuggestionsQuery(string Culture);

/// <summary>Ein Platz mit Vorschlägen nur für Bewertungen, die noch fehlen. <see cref="Shape"/> nur mit Höhenraster.</summary>
public record SiteRatingSuggestions(Guid DiveSiteId, string Name, string WaterBody, TerrainShape? Shape, IReadOnlyList<RatingSuggestion> Suggestions);

internal class GetRatingSuggestionsHandler(TauchplaetzeDbContext dbContext, ITerrainStore terrainFiles, TerrainShapeCache cache)
    : IQueryHandler<GetRatingSuggestionsQuery, IReadOnlyList<SiteRatingSuggestions>>
{
    private const int ParallelLoads = 8;

    public async Task<IReadOnlyList<SiteRatingSuggestions>> Handle(GetRatingSuggestionsQuery query, CancellationToken ct = default)
    {
        var sites = await dbContext.DiveSites.AsNoTracking()
            .Where(d => d.Status == DiveSiteStatus.Published
                && (d.DifficultyRating == null || d.WallRating == null || d.CurrentRating == null || d.WrecksRating == null || (d.Features & DiveSiteFeatures.Cave) == 0))
            .Select(d => new
            {
                d.Id,
                d.Slug,
                d.Name,
                d.OtherNames,
                d.DifficultyRating,
                d.WallRating,
                d.CurrentRating,
                d.WrecksRating,
                d.Features,
                Texts = d.Translations.Select(t => t.UnderwaterDescription).ToList(),
                d.WaterBody!.NameDe,
                d.WaterBody.NameEn,
                d.WaterBody.NameFr,
                d.WaterBody.NameIt,
                d.WaterBody.WaterBodyType,
                d.WaterBody.Elevation,
                TerrainFile = dbContext.SiteTerrains.Where(t => t.DiveSiteId == d.Id && t.Status == TerrainStatus.Ready).Select(t => t.File).FirstOrDefault(),
            })
            .ToListAsync(ct);

        var shapes = await Shapes([.. sites.Where(s => s.DifficultyRating == null || s.WallRating == null).Select(s => s.TerrainFile).OfType<string>()], ct);
        return [.. sites
            .Select(s =>
            {
                var shape = s.TerrainFile is { } file ? shapes.GetValueOrDefault(file) : null;
                IReadOnlyList<string> texts = [s.Name, s.OtherNames ?? "", .. s.Texts.OfType<string>()];
                var missing = RatingKnowledge.Apply(s.Slug, RatingEstimate.For(new RatingInput(s.WaterBodyType, s.Elevation, shape, texts)))
                    .Where(suggestion => suggestion.Field switch
                    {
                        RatingField.Difficulty => s.DifficultyRating is null,
                        RatingField.Wall => s.WallRating is null,
                        RatingField.Current => s.CurrentRating is null,
                        RatingField.Wrecks => s.WrecksRating is null,
                        _ => !s.Features.HasFlag(DiveSiteFeatures.Cave),
                    })
                    .ToList();
                return new SiteRatingSuggestions(s.Id, s.Name, WaterBodyNames.In(query.Culture, s.NameDe, s.NameEn, s.NameFr, s.NameIt), shape, missing);
            })
            .Where(s => s.Suggestions.Count > 0)
            .OrderBy(s => s.WaterBody, StringComparer.CurrentCulture)
            .ThenBy(s => s.Name, StringComparer.CurrentCulture)];
    }

    private async Task<IReadOnlyDictionary<string, TerrainShape>> Shapes(IReadOnlyList<string> files, CancellationToken ct)
    {
        var missing = files.Distinct().Where(f => !cache.TryGet(f, out _)).ToList();
        await Parallel.ForEachAsync(missing, new ParallelOptions { MaxDegreeOfParallelism = ParallelLoads, CancellationToken = ct }, async (file, token) =>
        {
            if (await terrainFiles.Load(file, token) is { } content)
            {
                cache.Set(file, TerrainShape.Of(content));
            }
        });

        var shapes = new Dictionary<string, TerrainShape>();
        foreach (var file in files)
        {
            if (cache.TryGet(file, out var shape) && shape is not null)
            {
                shapes[file] = shape;
            }
        }

        return shapes;
    }
}
