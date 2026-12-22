using Microsoft.EntityFrameworkCore;
using Tauchplaetze.Core.CrossCutting.Geo;
using Tauchplaetze.Core.CrossCutting.Time;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Data;
using Tauchplaetze.Core.Features.DiveSites;

namespace Tauchplaetze.Core.Features.FillingStations.Queries;

/// <summary>Die Seite einer öffentlichen Station (Story 016, «Seite pro Füllstation»). <c>null</c>: unbekannt oder nicht öffentlich.</summary>
public record GetFillingStationQuery(string Slug, string Culture);

/// <summary>Ein Gas der Station mit Preis als Text.</summary>
public record FillingStationGasItem(FillingGas Gas, string? Price);

/// <summary>Ein Tauchplatz in der Nähe der Station.</summary>
public record NearSite(string Slug, string Name, double DistanceKm);

/// <summary>
/// Eine Station mit allen Angaben. Texte in der Sprache der Seite, sonst auf Deutsch.
/// <see cref="IsStale"/>: Die letzte Prüfung ist älter als ein Jahr oder fehlt.
/// </summary>
public record FillingStationDetail(
    string Slug,
    string Name,
    FillingStationOperator Operator,
    bool HasOutdoorFilling,
    FillingStationAccess Access,
    string? MembershipUrl,
    double Latitude,
    double Longitude,
    string? PostalCode,
    string? Locality,
    string? Canton,
    string? WebsiteUrl,
    string? PriceListUrl,
    string? Phone,
    IReadOnlyList<FillingStationGasItem> Gases,
    string? Description,
    string? FillingHours,
    string? ShopHours,
    string? AccessDetails,
    string? Requirements,
    string? Instructions,
    string? Directions,
    SusvCredit Susv,
    DateOnly? CheckedAt,
    bool IsStale,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<NearSite> NearestSites);

internal class GetFillingStationHandler(TauchplaetzeDbContext dbContext, TimeProvider time) : IQueryHandler<GetFillingStationQuery, FillingStationDetail?>
{
    public async Task<FillingStationDetail?> Handle(GetFillingStationQuery query, CancellationToken ct = default)
    {
        var station = await dbContext.FillingStations
            .AsNoTracking()
            .Include(s => s.Gases)
            .Include(s => s.Translations)
            .AsSplitQuery()
            .FirstOrDefaultAsync(s => s.Slug == query.Slug && s.Status == FillingStationStatus.Published, ct);
        if (station is null)
        {
            return null;
        }

        var sites = await dbContext.DiveSites
            .AsNoTracking()
            .Where(d => d.Status == DiveSiteStatus.Published)
            .Select(d => new { d.Slug, d.Name, d.Location })
            .ToListAsync(ct);
        var nearest = sites
            .Select(s => new NearSite(s.Slug, s.Name, Math.Round(Distance.Km(station.Location, s.Location), 1)))
            .OrderBy(s => s.DistanceKm)
            .Take(FillingStationRules.NearestSitesCount)
            .ToList();

        string? Text(Func<Data.Entities.FillingStationTranslation, string?> field) => FillingStationProjection.Text(station, query.Culture, field);

        return new FillingStationDetail(
            station.Slug,
            station.Name,
            station.Operator,
            station.HasOutdoorFilling,
            station.Access,
            station.MembershipUrl,
            station.Location.Y,
            station.Location.X,
            station.PostalCode,
            station.Locality,
            station.Canton?.Trim(),
            station.WebsiteUrl,
            station.PriceListUrl,
            station.Phone,
            [.. station.Gases.OrderBy(g => g.Gas).Select(g => new FillingStationGasItem(g.Gas, g.Price))],
            Text(t => t.SusvDescription),
            Text(t => t.FillingHours),
            station.Operator == FillingStationOperator.Shop ? Text(t => t.ShopHours) : null,
            Text(t => t.AccessDetails),
            Text(t => t.Requirements),
            Text(t => t.Instructions),
            Text(t => t.Directions),
            FillingStationProjection.CreditOf(station, query.Culture),
            station.CheckedAt,
            FillingStationRules.IsStale(station.CheckedAt, SwissTime.Today(time)),
            station.UpdatedAt,
            nearest);
    }
}
