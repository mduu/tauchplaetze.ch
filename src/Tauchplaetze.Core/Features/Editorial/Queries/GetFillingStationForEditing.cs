using Microsoft.EntityFrameworkCore;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Data;
using Tauchplaetze.Core.Features.FillingStations;

namespace Tauchplaetze.Core.Features.Editorial.Queries;

/// <summary>
/// Eine Füllstation zum Bearbeiten: Inhalt der neuesten freigegebenen Version (die Basis). Ein Entwurf liefert den Inhalt des neuesten wartenden Vorschlags.
/// <c>null</c>: Es gibt die Station nicht, oder ihre Vorschläge sind alle abgelehnt oder geschwärzt.
/// </summary>
public record GetFillingStationForEditingQuery(Guid FillingStationId);

public record FillingStationForEditing(Guid Id, string Slug, FillingStationStatus Status, int BaseNumber, FillingStationContent Content, bool IsFromSusv);

internal class GetFillingStationForEditingHandler(TauchplaetzeDbContext dbContext, FillingStationRevisionWriter revisions)
    : IQueryHandler<GetFillingStationForEditingQuery, FillingStationForEditing?>
{
    public async Task<FillingStationForEditing?> Handle(GetFillingStationForEditingQuery query, CancellationToken ct = default)
    {
        var station = await dbContext.FillingStations.AsNoTracking().SingleOrDefaultAsync(s => s.Id == query.FillingStationId, ct);
        var baseRevision = await dbContext.FillingStationRevisions.AsNoTracking()
            .Where(r => r.FillingStationId == query.FillingStationId && (r.Status == RevisionStatus.Approved || (r.Status == RevisionStatus.Pending && r.RedactedAt == null)))
            .OrderByDescending(r => r.Status == RevisionStatus.Approved)
            .ThenByDescending(r => r.Number)
            .FirstOrDefaultAsync(ct);
        return station is null || baseRevision is null
            ? null
            : new FillingStationForEditing(station.Id, station.Slug, station.Status, baseRevision.Number, await revisions.Load(baseRevision, ct), station.SusvId is not null);
    }
}
