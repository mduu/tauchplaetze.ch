using Microsoft.EntityFrameworkCore;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Data;
using Tauchplaetze.Core.Features.FillingStations;

namespace Tauchplaetze.Core.Features.Editorial.Queries;

/// <summary>
/// Eine Füllstation zum Bearbeiten: Inhalt der neuesten freigegebenen Version (die Basis). Ein Entwurf liefert den Inhalt seines neuesten Vorschlags.
/// <c>null</c>: Es gibt die Station oder ihre erste Version nicht.
/// </summary>
public record GetFillingStationForEditingQuery(Guid FillingStationId);

public record FillingStationForEditing(Guid Id, string Slug, FillingStationStatus Status, int BaseNumber, FillingStationContent Content, bool IsFromSusv);

internal class GetFillingStationForEditingHandler(TauchplaetzeDbContext dbContext, FillingStationRevisionWriter revisions)
    : IQueryHandler<GetFillingStationForEditingQuery, FillingStationForEditing?>
{
    public async Task<FillingStationForEditing?> Handle(GetFillingStationForEditingQuery query, CancellationToken ct = default)
    {
        var station = await dbContext.FillingStations.AsNoTracking().SingleOrDefaultAsync(s => s.Id == query.FillingStationId, ct);
        var all = await dbContext.FillingStationRevisions.AsNoTracking().Where(r => r.FillingStationId == query.FillingStationId).OrderBy(r => r.Number).ToListAsync(ct);
        var baseRevision = all.LastOrDefault(r => r.Status == RevisionStatus.Approved) ?? all.LastOrDefault();
        return station is null || baseRevision is null
            ? null
            : new FillingStationForEditing(station.Id, station.Slug, station.Status, baseRevision.Number, await revisions.Load(baseRevision, ct), station.SusvId is not null);
    }
}
