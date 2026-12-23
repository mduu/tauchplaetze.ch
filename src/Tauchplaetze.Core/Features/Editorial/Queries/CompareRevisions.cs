using Microsoft.EntityFrameworkCore;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Data;
using Tauchplaetze.Core.Data.Entities;
using Tauchplaetze.Core.Features.Accounts;

namespace Tauchplaetze.Core.Features.Editorial.Queries;

/// <summary>
/// Die Felder, die sich von Version <paramref name="From"/> zu <paramref name="To"/> geändert haben. Ohne <paramref name="From"/>: alles von <paramref name="To"/>.
/// Nur für die Moderation, sonst null.
/// </summary>
public record CompareRevisionsQuery(Guid SubjectId, int? From, int To, string RequesterId, RevisionSubject Subject = RevisionSubject.DiveSite);

internal class CompareRevisionsHandler(TauchplaetzeDbContext dbContext, RevisionWriter revisions, FillingStationRevisionWriter stationRevisions, AccountRoles roles) : IQueryHandler<CompareRevisionsQuery, IReadOnlyList<FieldChange>?>
{
    public async Task<IReadOnlyList<FieldChange>?> Handle(CompareRevisionsQuery query, CancellationToken ct = default)
    {
        if (!(await roles.Of(query.RequesterId)).CanModerate)
        {
            return null;
        }

        var wanted = new[] { query.From, query.To }.OfType<int>().ToList();
        if (query.Subject == RevisionSubject.FillingStation)
        {
            return await Compare(
                await dbContext.FillingStationRevisions.AsNoTracking().Where(r => r.FillingStationId == query.SubjectId && wanted.Contains(r.Number)).ToListAsync(ct),
                query, async r => FillingStationDiff.Flatten(await stationRevisions.Load(r, ct)));
        }

        return await Compare(
            await dbContext.DiveSiteRevisions.AsNoTracking().Where(r => r.DiveSiteId == query.SubjectId && wanted.Contains(r.Number)).ToListAsync(ct),
            query, async r => ContentDiff.Flatten(await revisions.Load(r, ct)));
    }

    private static async Task<IReadOnlyList<FieldChange>?> Compare<TRevision>(List<TRevision> found, CompareRevisionsQuery query, Func<TRevision, Task<Dictionary<string, string?>>> fieldsOf)
        where TRevision : Revision
    {
        var to = found.SingleOrDefault(r => r.Number == query.To);
        var from = found.SingleOrDefault(r => r.Number == query.From);
        if (to is null || (query.From is not null && from is null))
        {
            return null;
        }

        return ContentDiff.Between(from is null ? [] : await fieldsOf(from), await fieldsOf(to));
    }
}
