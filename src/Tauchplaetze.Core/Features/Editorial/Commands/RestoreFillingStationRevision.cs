using Microsoft.EntityFrameworkCore;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Data;
using Tauchplaetze.Core.Features.Accounts;

namespace Tauchplaetze.Core.Features.Editorial.Commands;

/// <summary>Stellt eine frühere Version einer Füllstation als neue, freigegebene Version wieder her. Der Vermerk des SUSV und die Kontaktangaben bleiben, wie sie sind: Eine entfernte Nummer kommt so nicht zurück. Nur Moderation und Admin.</summary>
public record RestoreFillingStationRevisionCommand(string EditorId, Guid FillingStationId, int Number);

internal class RestoreFillingStationRevisionHandler(TauchplaetzeDbContext dbContext, FillingStationRevisionWriter revisions, AccountRoles roles, EditorialNotifications notifications)
    : ICommandHandler<RestoreFillingStationRevisionCommand, EditorialResult>
{
    public async Task<EditorialResult> Handle(RestoreFillingStationRevisionCommand command, CancellationToken ct = default)
    {
        if (RevisionFlow.ModerationError(await roles.Of(command.EditorId)) is { } notAllowed)
        {
            return EditorialResult.Fail(notAllowed);
        }

        var source = await dbContext.FillingStationRevisions.SingleOrDefaultAsync(r => r.FillingStationId == command.FillingStationId && r.Number == command.Number, ct);
        var station = await dbContext.FillingStations.WithContent().SingleOrDefaultAsync(s => s.Id == command.FillingStationId, ct);
        if (source is null || station is null)
        {
            return EditorialResult.Fail(EditorialError.NotFound);
        }

        if (source.RedactedAt is not null)
        {
            return EditorialResult.Fail(EditorialError.RedactedRevision);
        }

        var content = await revisions.Load(source, ct) with
        {
            SusvAttributionRemoved = station.SusvAttributionRemoved,
            ContactUrl = station.ContactUrl,
            Email = station.Email,
            Phone = station.Phone,
        };
        var revision = await revisions.Append(station, content, await revisions.LatestApproved(station.Id, ct), command.EditorId, $"#{source.Number}", ct);
        await revisions.Approve(station, revision, content, command.EditorId, ct);
        if (!await revisions.TrySave(ct))
        {
            return EditorialResult.Fail(EditorialError.Conflict);
        }

        await notifications.StationChanged(revision, station.Name, ct);
        return new EditorialResult([], Number: revision.Number, Status: revision.Status, FillingStationId: station.Id);
    }
}
