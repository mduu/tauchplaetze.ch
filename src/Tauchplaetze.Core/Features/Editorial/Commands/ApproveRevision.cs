using Microsoft.EntityFrameworkCore;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Data;
using Tauchplaetze.Core.Features.Accounts;

namespace Tauchplaetze.Core.Features.Editorial.Commands;

/// <summary>Gibt einen Vorschlag zu einem Platz oder einer Füllstation frei: Sein Inhalt geht online (`cms.md`, «Ablauf»). Nur Moderation und Admin.</summary>
public record ApproveRevisionCommand(string ReviewerId, Guid RevisionId);

internal class ApproveRevisionHandler(TauchplaetzeDbContext dbContext, RevisionWriter revisions, FillingStationRevisionWriter stationRevisions, AccountRoles roles, EditorialNotifications notifications)
    : ICommandHandler<ApproveRevisionCommand, EditorialResult>
{
    public async Task<EditorialResult> Handle(ApproveRevisionCommand command, CancellationToken ct = default)
    {
        var rights = await roles.Of(command.ReviewerId);
        if (RevisionFlow.ModerationError(rights) is { } notAllowed)
        {
            return EditorialResult.Fail(notAllowed);
        }

        var revision = await dbContext.DiveSiteRevisions.SingleOrDefaultAsync(r => r.Id == command.RevisionId, ct);
        if (revision is null)
        {
            return await ApproveStation(command, ct);
        }

        if (RevisionFlow.ApprovalError(revision) is { } error)
        {
            return EditorialResult.Fail(error);
        }

        var site = await dbContext.DiveSites.Include(d => d.Translations).Include(d => d.EntryPoints).ThenInclude(e => e.Translations).Include(d => d.Notices).ThenInclude(n => n.Translations)
            .SingleAsync(d => d.Id == revision.DiveSiteId, ct);
        var content = await revisions.Load(revision, ct);
        if (content.Slug != site.Slug && await dbContext.DiveSites.AnyAsync(d => d.Slug == content.Slug && d.Id != site.Id, ct))
        {
            return EditorialResult.Fail(EditorialError.InvalidSlug);
        }

        await revisions.Approve(site, revision, content, command.ReviewerId, ct);
        if (!await revisions.TrySave(ct))
        {
            return EditorialResult.Fail(EditorialError.Conflict);
        }

        await notifications.Approved(revision, site.Name, site.Slug, ct);
        return new EditorialResult([], site.Id, revision.Number, revision.Status);
    }

    private async Task<EditorialResult> ApproveStation(ApproveRevisionCommand command, CancellationToken ct)
    {
        var revision = await dbContext.FillingStationRevisions.SingleOrDefaultAsync(r => r.Id == command.RevisionId, ct);
        if (revision is null)
        {
            return EditorialResult.Fail(EditorialError.NotFound);
        }

        if (RevisionFlow.ApprovalError(revision) is { } error)
        {
            return EditorialResult.Fail(error);
        }

        var station = await dbContext.FillingStations.WithContent().SingleAsync(s => s.Id == revision.FillingStationId, ct);
        var content = await stationRevisions.Load(revision, ct);
        if (await dbContext.FillingStationRevisions.SingleOrDefaultAsync(r => r.FillingStationId == station.Id && r.Number == revision.BaseNumber, ct) is { } basis)
        {
            content = content.WithUnchangedContactOf(station, await stationRevisions.Load(basis, ct));
        }

        await stationRevisions.Approve(station, revision, content with { SusvAttributionRemoved = station.SusvAttributionRemoved }, command.ReviewerId, ct);
        if (!await stationRevisions.TrySave(ct))
        {
            return EditorialResult.Fail(EditorialError.Conflict);
        }

        await notifications.StationApproved(revision, station.Name, station.Slug, ct);
        return new EditorialResult([], Number: revision.Number, Status: revision.Status, FillingStationId: station.Id);
    }
}
