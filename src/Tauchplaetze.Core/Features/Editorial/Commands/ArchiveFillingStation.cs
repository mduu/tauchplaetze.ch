using Microsoft.EntityFrameworkCore;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Data;
using Tauchplaetze.Core.Features.Accounts;
using Tauchplaetze.Core.Features.FillingStations;
using Tauchplaetze.Core.Features.IndexNow;

namespace Tauchplaetze.Core.Features.Editorial.Commands;

/// <summary>
/// Nimmt eine Füllstation offline oder wieder online. Nur Moderation und Admin.
/// Zurück geht nur mit freigegebener Version: Einen abgelehnten Eintrag des SUSV stellt man zuerst aus seiner Version wieder her.
/// </summary>
public record ArchiveFillingStationCommand(string EditorId, Guid FillingStationId, bool Archived);

internal class ArchiveFillingStationHandler(TauchplaetzeDbContext dbContext, FillingStationRevisionWriter revisions, AccountRoles roles, TimeProvider time, IndexNowOutbox indexNow)
    : ICommandHandler<ArchiveFillingStationCommand, EditorialResult>
{
    public async Task<EditorialResult> Handle(ArchiveFillingStationCommand command, CancellationToken ct = default)
    {
        if (RevisionFlow.ModerationError(await roles.Of(command.EditorId)) is { } notAllowed)
        {
            return EditorialResult.Fail(notAllowed);
        }

        var station = await dbContext.FillingStations.SingleOrDefaultAsync(s => s.Id == command.FillingStationId && s.Status != FillingStationStatus.Draft, ct);
        if (station is null || (!command.Archived && await revisions.LatestApproved(station.Id, ct) is null))
        {
            return EditorialResult.Fail(EditorialError.NotFound);
        }

        var now = time.GetUtcNow();
        station.Status = command.Archived ? FillingStationStatus.Archived : FillingStationStatus.Published;
        station.FirstPublishedAt = command.Archived ? station.FirstPublishedAt : station.FirstPublishedAt ?? now;
        station.UpdatedAt = now;
        if (!await dbContext.TrySave(ct))
        {
            return EditorialResult.Fail(EditorialError.Conflict);
        }

        indexNow.FillingStationChanged(station.Slug);
        return new EditorialResult([], FillingStationId: station.Id);
    }
}
