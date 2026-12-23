using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Tauchplaetze.Core.Data;
using Tauchplaetze.Core.Data.Entities;

namespace Tauchplaetze.Core.Features.Editorial;

/// <summary>Wozu eine Version gehört.</summary>
public enum RevisionSubject
{
    DiveSite,
    FillingStation,
}

/// <summary>Eine Version mit Platz oder Station, Status, Datum und Notiz.</summary>
public record RevisionReference(string SiteSlug, string SiteName, int Number, RevisionStatus Status, DateTimeOffset At, string? Comment, RevisionSubject Subject = RevisionSubject.DiveSite);

/// <summary>
/// Alles, was über die Versionen eines ganzen Kontos geht, für Plätze und Füllstationen zusammen.
/// So vergisst weder Löschung noch Sperre noch Auskunft eine der Tabellen (`cms.md`, «Datenschutz in der History»).
/// </summary>
internal class AccountRevisions(TauchplaetzeDbContext dbContext)
{
    public async Task<int> Count(string userId, CancellationToken ct) =>
        await dbContext.DiveSiteRevisions.CountAsync(r => r.AuthorId == userId, ct)
        + await dbContext.FillingStationRevisions.CountAsync(r => r.AuthorId == userId, ct);

    public async Task<int> CountPending(string userId, CancellationToken ct) =>
        await dbContext.DiveSiteRevisions.CountAsync(r => r.AuthorId == userId && r.Status == RevisionStatus.Pending, ct)
        + await dbContext.FillingStationRevisions.CountAsync(r => r.AuthorId == userId && r.Status == RevisionStatus.Pending, ct);

    public async Task RejectPending(string userId, string moderatorId, DateTimeOffset now, CancellationToken ct)
    {
        await Reject(dbContext.DiveSiteRevisions);
        await Reject(dbContext.FillingStationRevisions);

        Task<int> Reject<TRevision>(IQueryable<TRevision> revisions)
            where TRevision : Revision =>
            revisions.Where(r => r.AuthorId == userId && r.Status == RevisionStatus.Pending).ExecuteUpdateAsync(r => r
                .SetProperty(x => x.Status, RevisionStatus.Rejected)
                .SetProperty(x => x.ReviewerId, moderatorId)
                .SetProperty(x => x.ReviewedAt, now), ct);
    }

    /// <summary>Die Versionen bleiben, ohne Bezug zum Konto.</summary>
    public async Task Anonymize(string userId, CancellationToken ct)
    {
        await Clear(dbContext.DiveSiteRevisions);
        await Clear(dbContext.FillingStationRevisions);

        async Task Clear<TRevision>(IQueryable<TRevision> revisions)
            where TRevision : Revision
        {
            await revisions.Where(r => r.AuthorId == userId).ExecuteUpdateAsync(r => r.SetProperty(x => x.AuthorId, (string?)null), ct);
            await revisions.Where(r => r.ReviewerId == userId).ExecuteUpdateAsync(r => r.SetProperty(x => x.ReviewerId, (string?)null), ct);
            await revisions.Where(r => r.RedactedBy == userId).ExecuteUpdateAsync(r => r.SetProperty(x => x.RedactedBy, (string?)null), ct);
        }
    }

    public Task<IReadOnlyList<RevisionReference>> Contributions(string userId, CancellationToken ct) =>
        References(r => r.AuthorId == userId, r => r.AuthorId == userId, ct);

    /// <summary>Freigaben und Ablehnungen fremder Vorschläge.</summary>
    public Task<IReadOnlyList<RevisionReference>> Reviews(string userId, CancellationToken ct) =>
        References(r => r.ReviewerId == userId && r.AuthorId != userId, r => r.ReviewerId == userId && r.AuthorId != userId, ct);

    private async Task<IReadOnlyList<RevisionReference>> References(
        Expression<Func<DiveSiteRevision, bool>> ofSites, Expression<Func<FillingStationRevision, bool>> ofStations, CancellationToken ct)
    {
        var sites = await dbContext.DiveSiteRevisions.AsNoTracking().Where(ofSites)
            .Join(dbContext.DiveSites, r => r.DiveSiteId, d => d.Id, (r, d) => new RevisionReference(d.Slug, d.Name, r.Number, r.Status, r.ReviewedAt ?? r.CreatedAt, r.Comment, RevisionSubject.DiveSite))
            .ToListAsync(ct);
        var stations = await dbContext.FillingStationRevisions.AsNoTracking().Where(ofStations)
            .Join(dbContext.FillingStations, r => r.FillingStationId, s => s.Id, (r, s) => new RevisionReference(s.Slug, s.Name, r.Number, r.Status, r.ReviewedAt ?? r.CreatedAt, r.Comment, RevisionSubject.FillingStation))
            .ToListAsync(ct);
        return [.. sites.Concat(stations).OrderByDescending(r => r.At)];
    }
}
