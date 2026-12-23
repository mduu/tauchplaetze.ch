using Microsoft.EntityFrameworkCore;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Data;
using Tauchplaetze.Core.Data.Entities;
using Tauchplaetze.Core.Features.Accounts;

namespace Tauchplaetze.Core.Features.Editorial.Queries;

/// <summary>Alle Versionen eines Platzes oder einer Füllstation im CMS, neueste zuerst, mit Status und Namen. Nur für die Moderation, sonst leer.</summary>
public record GetRevisionsQuery(Guid SubjectId, string RequesterId, RevisionSubject Subject = RevisionSubject.DiveSite);

internal class GetRevisionsHandler(TauchplaetzeDbContext dbContext, RevisionNames names, AccountRoles roles) : IQueryHandler<GetRevisionsQuery, IReadOnlyList<RevisionSummary>>
{
    public async Task<IReadOnlyList<RevisionSummary>> Handle(GetRevisionsQuery query, CancellationToken ct = default)
    {
        if (!(await roles.Of(query.RequesterId)).CanModerate)
        {
            return [];
        }

        IReadOnlyList<Revision> revisions = query.Subject == RevisionSubject.FillingStation
            ? await dbContext.FillingStationRevisions.AsNoTracking().Where(r => r.FillingStationId == query.SubjectId).OrderByDescending(r => r.Number).ToListAsync(ct)
            : await dbContext.DiveSiteRevisions.AsNoTracking().Where(r => r.DiveSiteId == query.SubjectId).OrderByDescending(r => r.Number).ToListAsync(ct);
        return await names.Summaries(revisions, publicView: false, ct);
    }
}
