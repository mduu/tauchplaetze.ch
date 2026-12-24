using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Data;

namespace Tauchplaetze.Core.Features.WaterBodies.Queries;

/// <summary>Ein aktives Gewässer über seinen Slug, mit dem Namen in der Sprache <paramref name="Culture"/>. <c>null</c>, wenn es keines gibt.</summary>
public record GetWaterBodyQuery(string Slug, string Culture);

/// <summary>Ein Gewässer mit Mittelpunkt für die Karte, dem Steckbrief (Story 014) und dem 3D-Modell, wenn es eines gibt.</summary>
public record WaterBodyDetails(int Id, string Slug, string Name, WaterBodyType Type, double Latitude, double Longitude, WaterBodyProfile? Profile = null, LakeModel? Model = null);

/// <summary>
/// Steckbrief: Fakten aus dem Seed, Höhe des Seespiegels, Grund und «bekannt für» in der Sprache der Anfrage (sonst Deutsch).
/// Für die Redaktion zusätzlich alle vier Texte.
/// </summary>
public record WaterBodyProfile(
    WaterBodyFacts Facts,
    int? Elevation,
    WaterBodyBottom Bottom,
    string? KnownFor,
    string? KnownForDe = null,
    string? KnownForEn = null,
    string? KnownForFr = null,
    string? KnownForIt = null)
{
    public bool IsEmpty => Facts == new WaterBodyFacts() && Elevation is null && Bottom == WaterBodyBottom.None && KnownFor is null;

    /// <summary>Mindestens eine Angabe ausser dem Link auf Wikipedia.</summary>
    public bool HasDetails =>
        Facts.MaxDepth is not null || Facts.AreaKm2 is not null || Facts.Reservoir || Facts.Inflows is { Count: > 0 } || Facts.Outflows is { Count: > 0 }
        || Elevation is not null || Bottom != WaterBodyBottom.None || KnownFor is not null;
}

internal class GetWaterBodyHandler(TauchplaetzeDbContext dbContext) : IQueryHandler<GetWaterBodyQuery, WaterBodyDetails?>
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<WaterBodyDetails?> Handle(GetWaterBodyQuery query, CancellationToken ct = default)
    {
        var water = await dbContext.WaterBodies
            .AsNoTracking()
            .Where(w => w.Slug == query.Slug && w.IsActive)
            .Select(w => new
            {
                w.Id, w.Slug, w.NameDe, w.NameEn, w.NameFr, w.NameIt, w.WaterBodyType, w.Centroid,
                w.Facts, w.Elevation, w.Bottom, w.KnownForDe, w.KnownForEn, w.KnownForFr, w.KnownForIt,
            })
            .SingleOrDefaultAsync(ct);

        return water is null
            ? null
            : new WaterBodyDetails(
                water.Id,
                water.Slug,
                WaterBodyNames.In(query.Culture, water.NameDe, water.NameEn, water.NameFr, water.NameIt),
                water.WaterBodyType,
                water.Centroid.Y,
                water.Centroid.X,
                new WaterBodyProfile(
                    ReadFacts(water.Facts),
                    water.Elevation,
                    water.Bottom,
                    query.Culture switch
                    {
                        "en" => water.KnownForEn,
                        "fr" => water.KnownForFr,
                        "it" => water.KnownForIt,
                        _ => null,
                    } ?? water.KnownForDe,
                    water.KnownForDe,
                    water.KnownForEn,
                    water.KnownForFr,
                    water.KnownForIt),
                LakeModels.For(water.Slug));
    }

    private static WaterBodyFacts ReadFacts(string? json) =>
        json is null ? new WaterBodyFacts() : JsonSerializer.Deserialize<WaterBodyFacts>(json, JsonOptions) ?? new WaterBodyFacts();
}
