using Microsoft.EntityFrameworkCore;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Data;
using Tauchplaetze.Core.Features.Accounts;
using Tauchplaetze.Core.Features.FillingStations;

namespace Tauchplaetze.Core.Features.Editorial.Commands;

/// <summary>
/// Lehnt einen Vorschlag zu einem Platz oder einer Füllstation mit Begründung ab. Die Autorin oder der Autor bekommt eine Mail. Nur Moderation und Admin.
/// Ein abgelehnter neuer Eintrag des SUSV kommt ins Archiv. So schlägt ihn der Abgleich nicht neu vor.
/// </summary>
public record RejectRevisionCommand(string ReviewerId, Guid RevisionId, string Reason);

internal class RejectRevisionHandler(TauchplaetzeDbContext dbContext, AccountRoles roles, EditorialNotifications notifications, TimeProvider time)
    : ICommandHandler<RejectRevisionCommand, EditorialResult>
{
    public async Task<EditorialResult> Handle(RejectRevisionCommand command, CancellationToken ct = default)
    {
        var rights = await roles.Of(command.ReviewerId);
        if (RevisionFlow.ModerationError(rights) is { } notAllowed)
        {
            return EditorialResult.Fail(notAllowed);
        }

        var revision = await dbContext.DiveSiteRevisions.SingleOrDefaultAsync(r => r.Id == command.RevisionId, ct);
        if (revision is null)
        {
            return await RejectStation(command, ct);
        }

        if (revision.Status != RevisionStatus.Pending)
        {
            return EditorialResult.Fail(EditorialError.NotPending);
        }

        RevisionFlow.Reject(revision, command.ReviewerId, command.Reason, time.GetUtcNow());
        if (!await dbContext.TrySave(ct))
        {
            return EditorialResult.Fail(EditorialError.Conflict);
        }

        var siteName = await dbContext.DiveSites.Where(d => d.Id == revision.DiveSiteId).Select(d => d.Name).SingleAsync(ct);
        await notifications.Rejected(revision, siteName, ct);
        return new EditorialResult([], revision.DiveSiteId, revision.Number, revision.Status);
    }

    private async Task<EditorialResult> RejectStation(RejectRevisionCommand command, CancellationToken ct)
    {
        var revision = await dbContext.FillingStationRevisions.SingleOrDefaultAsync(r => r.Id == command.RevisionId, ct);
        if (revision is null)
        {
            return EditorialResult.Fail(EditorialError.NotFound);
        }

        if (revision.Status != RevisionStatus.Pending)
        {
            return EditorialResult.Fail(EditorialError.NotPending);
        }

        var station = await dbContext.FillingStations.SingleAsync(s => s.Id == revision.FillingStationId, ct);
        RevisionFlow.Reject(revision, command.ReviewerId, command.Reason, time.GetUtcNow());
        if (station.Status == FillingStationStatus.Draft && revision.Origin == RevisionOrigin.Susv)
        {
            station.Status = FillingStationStatus.Archived;
        }

        if (!await dbContext.TrySave(ct))
        {
            return EditorialResult.Fail(EditorialError.Conflict);
        }

        await notifications.Rejected(revision, station.Name, ct);
        return new EditorialResult([], Number: revision.Number, Status: revision.Status, FillingStationId: station.Id);
    }
}
