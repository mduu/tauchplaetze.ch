using Microsoft.EntityFrameworkCore;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Data;
using Tauchplaetze.Core.Data.Entities;
using Tauchplaetze.Core.Features.DiveSites.Queries;
using Tauchplaetze.Core.Features.FillingStations;

namespace Tauchplaetze.Core.Features.Editorial.Queries;

/// <summary>
/// Die öffentliche History einer Füllstation: nur freigegebene Versionen ohne Schwärzung, Namen nur mit Einwilligung (`cms.md`, «History»).
/// <paramref name="Number"/>: dazu die Änderungen dieser Version.
/// </summary>
public record GetPublicStationRevisionsQuery(string Slug, int? Number = null);

/// <summary><see cref="Changes"/> ist <c>null</c> ohne gewählte Version oder wenn ihre Basis nicht öffentlich ist.</summary>
public record PublicStationRevisions(PublicRevisions History, IReadOnlyList<FieldChange>? Changes);

internal class GetPublicStationRevisionsHandler(TauchplaetzeDbContext dbContext, FillingStationRevisionWriter revisions, RevisionNames names)
    : IQueryHandler<GetPublicStationRevisionsQuery, PublicStationRevisions?>
{
    public async Task<PublicStationRevisions?> Handle(GetPublicStationRevisionsQuery query, CancellationToken ct = default)
    {
        var station = await dbContext.FillingStations.AsNoTracking().SingleOrDefaultAsync(s => s.Slug == query.Slug && s.Status == FillingStationStatus.Published, ct);
        if (station is null)
        {
            return null;
        }

        var approved = await dbContext.FillingStationRevisions.AsNoTracking()
            .Where(r => r.FillingStationId == station.Id && r.Status == RevisionStatus.Approved && r.RedactedAt == null)
            .OrderByDescending(r => r.Number)
            .ToListAsync(ct);
        return new PublicStationRevisions(
            new PublicRevisions(station.Name, station.Slug, await names.Summaries(approved, publicView: true, ct)),
            approved.SingleOrDefault(r => r.Number == query.Number) is { } selected ? await ChangesOf(selected, approved, ct) : null);
    }

    private async Task<IReadOnlyList<FieldChange>?> ChangesOf(FillingStationRevision selected, List<FillingStationRevision> approved, CancellationToken ct)
    {
        var from = approved.SingleOrDefault(r => r.Number == selected.BaseNumber);
        if (selected.BaseNumber is not null && from is null)
        {
            return null;
        }

        return FillingStationDiff.WithoutContactValues(ContentDiff.Between(
            from is null ? [] : FillingStationDiff.Flatten(await revisions.Load(from, ct)),
            FillingStationDiff.Flatten(await revisions.Load(selected, ct))));
    }
}
