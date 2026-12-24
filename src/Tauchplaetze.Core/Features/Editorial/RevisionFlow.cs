using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Tauchplaetze.Core.Data;
using Tauchplaetze.Core.Data.Entities;
using Tauchplaetze.Core.Features.Accounts;

namespace Tauchplaetze.Core.Features.Editorial;

/// <summary>Der Ablauf einer Version, gleich für Plätze und Füllstationen (`cms.md`, «Ablauf»).</summary>
internal static class RevisionFlow
{
    private const int DuplicateIndexRow = 2601;

    private const int DuplicateKey = 2627;

    public static EditorialError? ModerationError(AccountRights rights) =>
        rights.CanModerate ? null : rights.IsBlocked ? EditorialError.Blocked : EditorialError.NotAllowed;

    public static EditorialError? ApprovalError(Revision revision) =>
        revision.Status != RevisionStatus.Pending ? EditorialError.NotPending
        : revision.RedactedAt is not null ? EditorialError.RedactedRevision
        : null;

    /// <summary>Ohne <paramref name="reviewerId"/> bei einer Version ohne Person, etwa vom Abgleich mit dem SUSV.</summary>
    public static void Approve(Revision revision, string? reviewerId, DateTimeOffset now)
    {
        revision.Status = RevisionStatus.Approved;
        revision.ReviewerId = reviewerId;
        revision.ReviewedAt = now;
    }

    public static void Reject(Revision revision, string reviewerId, string? reason, DateTimeOffset now)
    {
        revision.Status = RevisionStatus.Rejected;
        revision.ReviewerId = reviewerId;
        revision.ReviewedAt = now;
        revision.ReviewComment = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
    }

    /// <summary>Schwärzt eine Version oder hebt die Schwärzung auf. Die veröffentlichte Version lässt sich nicht schwärzen.</summary>
    public static EditorialError? Redact(Revision revision, bool redact, int? publishedNumber, string moderatorId, DateTimeOffset now)
    {
        if (redact && revision.RedactedAt is null)
        {
            if (publishedNumber == revision.Number)
            {
                return EditorialError.PublishedRevision;
            }

            revision.RedactedAt = now;
            revision.RedactedBy = moderatorId;
        }
        else if (!redact)
        {
            revision.RedactedAt = null;
            revision.RedactedBy = null;
        }

        return null;
    }

    /// <summary><c>false</c>: Jemand hat dieselbe Station oder den Status derselben Version gleichzeitig geändert, nichts ist gespeichert.</summary>
    public static async Task<bool> TrySave(this TauchplaetzeDbContext dbContext, CancellationToken ct)
    {
        try
        {
            await dbContext.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateException ex) when (ex is DbUpdateConcurrencyException || ex.InnerException is SqlException { Number: DuplicateIndexRow or DuplicateKey })
        {
            return false;
        }
    }
}
