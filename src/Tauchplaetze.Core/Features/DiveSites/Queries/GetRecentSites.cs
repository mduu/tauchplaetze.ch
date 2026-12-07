using Microsoft.EntityFrameworkCore;
using Tauchplaetze.Core.CrossCutting.Time;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Data;
using Tauchplaetze.Core.Features.Forecasts.Calculation;
using Tauchplaetze.Core.Features.Media;
using Tauchplaetze.Core.Features.Susv;
using Tauchplaetze.Core.Features.WaterBodies;

namespace Tauchplaetze.Core.Features.DiveSites.Queries;

/// <summary>Die Kacheln «Zuletzt angesehen» mit den Werten von heute (`ux.md`, «Platzseite»). Die Reihenfolge der Slugs bleibt.</summary>
public record GetRecentSitesQuery(string Culture, IReadOnlyList<string> Slugs);

/// <summary>Ein Platz für «Zuletzt angesehen». Ohne Prognose von heute sind Index und Schichtung <c>null</c>.</summary>
public record RecentSite(
    string Slug,
    string Name,
    string? Municipality,
    string? Canton,
    string WaterBodyName,
    WaterBodyType WaterBodyType,
    string? HeroUrl,
    decimal? DiveIndexToday,
    decimal? SurfaceTemperature,
    decimal? TemperatureAt20m,
    decimal? ThermoclineTop,
    decimal? ThermoclineBottom,
    bool ThermoclineUndetermined,
    SiteSymbols Symbols)
{
    public bool HasDepthProfile => WaterBodyType != WaterBodyType.River;
}

internal class GetRecentSitesHandler(TauchplaetzeDbContext dbContext, PublicSusvData susvData, IMediaStore media, TimeProvider time) : IQueryHandler<GetRecentSitesQuery, IReadOnlyList<RecentSite>>
{
    /// <summary>So viele Plätze merkt sich der Browser höchstens.</summary>
    public const int MaxSites = 10;

    private const int ThumbWidth = 480;

    public async Task<IReadOnlyList<RecentSite>> Handle(GetRecentSitesQuery query, CancellationToken ct = default)
    {
        var slugs = query.Slugs.Where(s => !string.IsNullOrWhiteSpace(s)).Distinct().Take(MaxSites).ToList();
        if (slugs.Count == 0)
        {
            return [];
        }

        var today = SwissTime.Today(time);
        var restrictions = await SiteRestrictions.Load(dbContext, susvData, ct);
        var sources = await SiteSymbolSources.Load(dbContext, susvData, ct);
        var rows = await dbContext.DiveSites
            .AsNoTracking()
            .Where(d => d.Status == DiveSiteStatus.Published && slugs.Contains(d.Slug))
            .Select(d => new
            {
                d.Id,
                d.Slug,
                d.Name,
                d.Municipality,
                d.Canton,
                d.DifficultyRating,
                d.MaxDepth,
                d.WallRating,
                d.WrecksRating,
                d.Features,
                Water = new { d.WaterBody!.NameDe, d.WaterBody.NameEn, d.WaterBody.NameFr, d.WaterBody.NameIt, d.WaterBody.WaterBodyType, d.WaterBody.Elevation },
                Hero = dbContext.MediaItems
                    .Where(m => m.Id == d.HeroMediaId && m.IsPublic && m.Kind == MediaKind.Photo)
                    .Select(m => new { m.Id, m.Width })
                    .FirstOrDefault(),
                Forecast = dbContext.DailyForecasts
                    .Where(f => f.DiveSiteId == d.Id && f.Date == today)
                    .Select(f => new { f.DiveIndex, f.SurfaceTemperature, f.TemperatureAt20m, f.ThermoclineTop, f.ThermoclineBottom })
                    .FirstOrDefault(),
            })
            .ToListAsync(ct);

        return [.. rows
            .OrderBy(r => slugs.IndexOf(r.Slug))
            .Select(r =>
            {
                var thermocline = StoredThermocline.Find(r.Forecast?.ThermoclineTop, r.Forecast?.ThermoclineBottom);
                return new RecentSite(
                    r.Slug,
                    r.Name,
                    r.Municipality,
                    r.Canton,
                    WaterBodyNames.In(query.Culture, r.Water.NameDe, r.Water.NameEn, r.Water.NameFr, r.Water.NameIt),
                    r.Water.WaterBodyType,
                    r.Hero is { } hero ? media.PublicUri(hero.Id, MediaFiles.Rendition(Thumb(hero.Width))).ToString() : null,
                    r.Forecast?.DiveIndex,
                    r.Forecast?.SurfaceTemperature,
                    r.Forecast?.TemperatureAt20m,
                    thermocline.Layer is null ? null : r.Forecast?.ThermoclineTop,
                    thermocline.Layer is null ? null : r.Forecast?.ThermoclineBottom,
                    r.Forecast is not null && thermocline.Undetermined,
                    sources.For(r.Id, restrictions[r.Id].WorstOn(today), r.DifficultyRating, r.MaxDepth, r.WallRating, r.WrecksRating, r.Features, r.Water.WaterBodyType, r.Water.Elevation));
            })];
    }

    private static int Thumb(int width) =>
        MediaFiles.WidthsFor(width) is var widths && widths.FirstOrDefault(w => w >= ThumbWidth) is var fit and > 0 ? fit : widths[^1];
}
