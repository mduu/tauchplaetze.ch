using Microsoft.EntityFrameworkCore;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Data;
using Tauchplaetze.Core.Features.FillingStations;

namespace Tauchplaetze.Core.Features.Editorial.Queries;

/// <summary>
/// Eine Füllstation zum Bearbeiten, gesucht über die Id oder als öffentliche Station über den Slug: Inhalt der neuesten freigegebenen Version (die Basis) mit den heutigen Kontaktangaben der Station. Ein Entwurf liefert den Inhalt des neuesten wartenden Vorschlags.
/// <c>null</c>: Es gibt die Station nicht, oder ihre Vorschläge sind alle abgelehnt oder geschwärzt.
/// </summary>
public record GetFillingStationForEditingQuery(Guid? FillingStationId, string? Slug = null);

public record FillingStationForEditing(Guid Id, string Slug, FillingStationStatus Status, int BaseNumber, FillingStationContent Content, bool IsFromSusv);

internal class GetFillingStationForEditingHandler(TauchplaetzeDbContext dbContext, FillingStationRevisionWriter revisions)
    : IQueryHandler<GetFillingStationForEditingQuery, FillingStationForEditing?>
{
    public async Task<FillingStationForEditing?> Handle(GetFillingStationForEditingQuery query, CancellationToken ct = default)
    {
        var station = await dbContext.FillingStations.AsNoTracking().SingleOrDefaultAsync(
            s => query.FillingStationId != null ? s.Id == query.FillingStationId : s.Slug == query.Slug && s.Status == FillingStationStatus.Published, ct);
        if (station is null)
        {
            return null;
        }

        var baseRevision = await dbContext.FillingStationRevisions.AsNoTracking()
            .Where(r => r.FillingStationId == station.Id && (r.Status == RevisionStatus.Approved || (r.Status == RevisionStatus.Pending && r.RedactedAt == null)))
            .OrderByDescending(r => r.Status == RevisionStatus.Approved)
            .ThenByDescending(r => r.Number)
            .FirstOrDefaultAsync(ct);
        if (baseRevision is null)
        {
            return null;
        }

        var content = await revisions.Load(baseRevision, ct);
        content = baseRevision.Status == RevisionStatus.Approved ? content.WithContactOf(station) : content;
        return new FillingStationForEditing(station.Id, station.Slug, station.Status, baseRevision.Number, content, station.SusvId is not null);
    }
}
