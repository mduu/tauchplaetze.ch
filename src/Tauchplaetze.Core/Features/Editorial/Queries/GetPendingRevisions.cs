using Microsoft.EntityFrameworkCore;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Data;
using Tauchplaetze.Core.Data.Entities;
using Tauchplaetze.Core.Features.Accounts;

namespace Tauchplaetze.Core.Features.Editorial.Queries;

/// <summary>Alle offenen Vorschläge zu Plätzen und Füllstationen, älteste zuerst, mit Alter der Basis (`cms.md`, «Vorschläge prüfen»). Nur für Moderation und Admin, sonst leer.</summary>
public record GetPendingRevisionsQuery(string ModeratorId);

/// <summary>Ein offener Vorschlag. <see cref="BaseIsOutdated"/>: Seit der Basis wurde eine andere Version freigegeben.</summary>
public record PendingRevision(RevisionSubject Subject, Guid SubjectId, string Name, RevisionSummary Revision, bool BaseIsOutdated);

internal class GetPendingRevisionsHandler(TauchplaetzeDbContext dbContext, RevisionNames names, AccountRoles roles) : IQueryHandler<GetPendingRevisionsQuery, IReadOnlyList<PendingRevision>>
{
    public async Task<IReadOnlyList<PendingRevision>> Handle(GetPendingRevisionsQuery query, CancellationToken ct = default)
    {
        if (!(await roles.Of(query.ModeratorId)).IsModerator)
        {
            return [];
        }

        var sites = await dbContext.DiveSiteRevisions.AsNoTracking()
            .Where(r => r.Status == RevisionStatus.Pending)
            .Join(dbContext.DiveSites, r => r.DiveSiteId, d => d.Id, (r, d) => new
            {
                Revision = r,
                d.Name,
                Latest = dbContext.DiveSiteRevisions.Where(a => a.DiveSiteId == d.Id && a.Status == RevisionStatus.Approved).Max(a => (int?)a.Number),
            })
            .ToListAsync(ct);
        var stations = await dbContext.FillingStationRevisions.AsNoTracking()
            .Where(r => r.Status == RevisionStatus.Pending)
            .Join(dbContext.FillingStations, r => r.FillingStationId, s => s.Id, (r, s) => new
            {
                Revision = r,
                s.Name,
                Latest = dbContext.FillingStationRevisions.Where(a => a.FillingStationId == s.Id && a.Status == RevisionStatus.Approved).Max(a => (int?)a.Number),
            })
            .ToListAsync(ct);

        List<(Revision Revision, RevisionSubject Subject, Guid SubjectId, string Name, int? Latest)> pending =
        [
            .. sites.Select(x => ((Revision)x.Revision, RevisionSubject.DiveSite, x.Revision.DiveSiteId, x.Name, x.Latest)),
            .. stations.Select(x => ((Revision)x.Revision, RevisionSubject.FillingStation, x.Revision.FillingStationId, x.Name, x.Latest)),
        ];
        pending = [.. pending.OrderBy(p => p.Revision.CreatedAt)];
        var summaries = await names.Summaries([.. pending.Select(p => p.Revision)], publicView: false, ct);
        return [.. pending.Zip(summaries, (p, summary) => new PendingRevision(p.Subject, p.SubjectId, p.Name, summary, p.Revision.BaseNumber is { } number && p.Latest > number))];
    }
}
