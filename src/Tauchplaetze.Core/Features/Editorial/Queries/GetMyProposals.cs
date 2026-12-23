using Microsoft.EntityFrameworkCore;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Data;
using Tauchplaetze.Core.Data.Entities;
using Tauchplaetze.Core.Features.DiveSites;
using Tauchplaetze.Core.Features.FillingStations;

namespace Tauchplaetze.Core.Features.Editorial.Queries;

/// <summary>
/// Die eigenen Vorschläge einer Person zu Plätzen und Füllstationen, neuste zuerst (`cms.md`, «Was Mitwirkende sehen»). Eigene Änderungen, die sie selbst
/// freigegeben hat (Moderation), sind keine Vorschläge. Optional nur ein Platz oder eine Station, oder nur wartende.
/// </summary>
public record GetMyProposalsQuery(string UserId, Guid? SubjectId = null, bool PendingOnly = false);

/// <summary>Ein eigener Vorschlag mit Status und, bei Ablehnung, der Begründung. <see cref="SiteSlug"/> nur, wenn der Platz oder die Station öffentlich ist.</summary>
public record MyProposal(
    Guid RevisionId,
    Guid SubjectId,
    string SiteName,
    int Number,
    RevisionStatus Status,
    DateTimeOffset SubmittedAt,
    DateTimeOffset? ReviewedAt,
    string? Comment,
    string? ReviewComment,
    string? SiteSlug = null,
    RevisionSubject Subject = RevisionSubject.DiveSite);

internal class GetMyProposalsHandler(TauchplaetzeDbContext dbContext) : IQueryHandler<GetMyProposalsQuery, IReadOnlyList<MyProposal>>
{
    public async Task<IReadOnlyList<MyProposal>> Handle(GetMyProposalsQuery query, CancellationToken ct = default)
    {
        var sites = await Of(dbContext.DiveSiteRevisions, query)
            .Where(r => query.SubjectId == null || r.DiveSiteId == query.SubjectId)
            .Join(dbContext.DiveSites, r => r.DiveSiteId, d => d.Id, (r, d) => new MyProposal(
                r.Id, d.Id, d.Name, r.Number, r.Status, r.CreatedAt, r.ReviewedAt, r.Comment, r.ReviewComment,
                d.Status == DiveSiteStatus.Published ? d.Slug : null, RevisionSubject.DiveSite))
            .ToListAsync(ct);
        var stations = await Of(dbContext.FillingStationRevisions, query)
            .Where(r => query.SubjectId == null || r.FillingStationId == query.SubjectId)
            .Join(dbContext.FillingStations, r => r.FillingStationId, s => s.Id, (r, s) => new MyProposal(
                r.Id, s.Id, s.Name, r.Number, r.Status, r.CreatedAt, r.ReviewedAt, r.Comment, r.ReviewComment,
                s.Status == FillingStationStatus.Published ? s.Slug : null, RevisionSubject.FillingStation))
            .ToListAsync(ct);
        return [.. sites.Concat(stations).OrderByDescending(p => p.SubmittedAt).ThenByDescending(p => p.Number)];
    }

    private static IQueryable<TRevision> Of<TRevision>(IQueryable<TRevision> revisions, GetMyProposalsQuery query)
        where TRevision : Revision =>
        revisions.AsNoTracking().Where(r => r.AuthorId == query.UserId && (r.ReviewerId == null || r.ReviewerId != query.UserId)
            && (!query.PendingOnly || r.Status == RevisionStatus.Pending));
}
