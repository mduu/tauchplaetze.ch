using Microsoft.EntityFrameworkCore;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Data;
using Tauchplaetze.Core.Features.Accounts;
using Tauchplaetze.Core.Features.FillingStations;
using Tauchplaetze.Core.Features.Media;
using Tauchplaetze.Core.Features.Translations;

namespace Tauchplaetze.Core.Features.Editorial.Commands;

/// <summary>
/// Speichert eine Änderung an einer Füllstation als neue Version auf der Basis <paramref name="BaseNumber"/>, wie bei den Plätzen (`cms.md`, «Ablauf»).
/// Ohne Änderung entsteht nur eine Version, wenn <paramref name="ConfirmsCheck"/> Preise und Zeiten als geprüft meldet.
/// <paramref name="ConfirmsContact"/>: Der Betreiber veröffentlicht E-Mail und Telefon selbst.
/// </summary>
public record ProposeFillingStationChangeCommand(string EditorId, Guid FillingStationId, int BaseNumber, FillingStationContent Content, string? Comment, bool ConfirmsCheck = false, bool ConfirmsContact = false);

internal class ProposeFillingStationChangeHandler(
    TauchplaetzeDbContext dbContext, FillingStationRevisionWriter revisions, AccountRoles roles, AccountRevisions accountRevisions, MediaPublisher media, EditorialNotifications notifications)
    : ICommandHandler<ProposeFillingStationChangeCommand, EditorialResult>
{
    public async Task<EditorialResult> Handle(ProposeFillingStationChangeCommand command, CancellationToken ct = default)
    {
        var rights = await roles.Of(command.EditorId);
        if (!rights.CanWrite)
        {
            return EditorialResult.Fail(EditorialError.Blocked);
        }

        var station = await dbContext.FillingStations.WithContent().SingleOrDefaultAsync(s => s.Id == command.FillingStationId && s.Status != FillingStationStatus.Archived, ct);
        var baseRevision = await dbContext.FillingStationRevisions.SingleOrDefaultAsync(r => r.FillingStationId == command.FillingStationId && r.Number == command.BaseNumber, ct);
        if (station is null || baseRevision is null)
        {
            return EditorialResult.Fail(EditorialError.NotFound);
        }

        if (!rights.IsModerator && await accountRevisions.CountPending(command.EditorId, ct) >= Proposals.MaxPending)
        {
            return EditorialResult.Fail(EditorialError.TooManyPending);
        }

        var current = FillingStationContentMapping.FromEntity(station);
        var content = Proposals.ClearMachineTranslationOfEditedTexts(command.Content, current, await MachineTranslatedCultures(command.Content, ct));
        content = rights.CanAdminister ? content : content with { SusvAttributionRemoved = current.SusvAttributionRemoved };
        content = await media.WithoutDeleted(content, ct);
        var errors = FillingStationValidation.Errors(content).ToList();
        if (!errors.Contains(EditorialError.InvalidMedia) && await media.UsesForbidden(RevisionSubject.FillingStation, station.Id, content.MediaList, command.EditorId, rights.IsModerator, ct))
        {
            errors.Add(EditorialError.InvalidMedia);
        }

        if (!command.ConfirmsContact && FillingStationValidation.NeedsContactConfirmation(content, current))
        {
            errors.Add(EditorialError.ContactNotConfirmed);
        }

        if (errors.Count > 0)
        {
            return new EditorialResult(errors);
        }

        if (!command.ConfirmsCheck && DiveSiteSnapshot.HashOf(FillingStationSnapshot.ToJson(content)) == baseRevision.SnapshotHash)
        {
            return new EditorialResult([], Number: baseRevision.Number, Status: baseRevision.Status, NoChange: true, FillingStationId: station.Id);
        }

        var revision = await revisions.Append(station, content, command.BaseNumber, command.EditorId, command.Comment, ct, confirmsCheck: command.ConfirmsCheck);
        if (rights.IsModerator)
        {
            await revisions.Approve(station, revision, content, command.EditorId, ct);
        }

        if (!await revisions.TrySave(ct))
        {
            return EditorialResult.Fail(EditorialError.Conflict);
        }

        await (rights.IsModerator
            ? notifications.StationChanged(revision, content.Name, ct)
            : notifications.ProposalSubmitted(revision, content.Name, isNewSite: false, ct));
        return new EditorialResult([], Number: revision.Number, Status: revision.Status, FillingStationId: station.Id);
    }

    /// <summary>Sprachen, deren Text genau so aus einer maschinellen Übersetzung stammt (`MachineTranslations`).</summary>
    private async Task<IReadOnlySet<string>> MachineTranslatedCultures(FillingStationContent content, CancellationToken ct)
    {
        var hashes = content.Translations.Where(t => t.IsMachineTranslated).ToDictionary(StationTextFields.HashOf, t => t.Culture);
        var known = await dbContext.MachineTranslations.Where(t => hashes.Keys.Contains(t.ResultHash)).Select(t => t.ResultHash).Distinct().ToListAsync(ct);
        return known.Select(h => hashes[h]).ToHashSet();
    }
}
