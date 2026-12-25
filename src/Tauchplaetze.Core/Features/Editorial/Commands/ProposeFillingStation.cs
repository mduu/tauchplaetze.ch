using Microsoft.EntityFrameworkCore;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Data;
using Tauchplaetze.Core.Features.Accounts;
using Tauchplaetze.Core.Features.DiveSites;
using Tauchplaetze.Core.Features.FillingStations;

namespace Tauchplaetze.Core.Features.Editorial.Commands;

/// <summary>
/// Schlägt eine neue Füllstation vor (Story 016, «Redaktion»). Sie bleibt Entwurf bis zur Freigabe. Moderation und Admin geben beim Speichern selbst frei.
/// <paramref name="ConfirmsCheck"/>: Preise und Zeiten sind geprüft. <paramref name="ConfirmsContact"/>: Der Betreiber veröffentlicht E-Mail und Telefon selbst.
/// </summary>
public record ProposeFillingStationCommand(string EditorId, FillingStationContent Content, string? Comment, bool ConfirmsCheck = false, bool ConfirmsContact = false);

internal class ProposeFillingStationHandler(
    TauchplaetzeDbContext dbContext, FillingStationRevisionWriter revisions, AccountRoles roles, AccountRevisions accountRevisions, EditorialNotifications notifications)
    : ICommandHandler<ProposeFillingStationCommand, EditorialResult>
{
    public async Task<EditorialResult> Handle(ProposeFillingStationCommand command, CancellationToken ct = default)
    {
        var rights = await roles.Of(command.EditorId);
        if (!rights.CanWrite)
        {
            return EditorialResult.Fail(EditorialError.Blocked);
        }

        if (!rights.IsModerator && await accountRevisions.CountPending(command.EditorId, ct) >= Proposals.MaxPending)
        {
            return EditorialResult.Fail(EditorialError.TooManyPending);
        }

        var content = Proposals.WithoutMachineTranslation(command.Content) with { SusvAttributionRemoved = false, Media = null, HeroMediaId = null };
        var errors = FillingStationValidation.Errors(content).ToList();
        if (!command.ConfirmsContact && FillingStationValidation.NeedsContactConfirmation(content, current: null))
        {
            errors.Add(EditorialError.ContactNotConfirmed);
        }

        if (errors.Count > 0)
        {
            return new EditorialResult(errors);
        }

        var station = revisions.NewDraft(content, await FreeSlug(content, ct));
        var revision = await revisions.Append(station, content, null, command.EditorId, command.Comment, ct, confirmsCheck: command.ConfirmsCheck);
        if (rights.IsModerator)
        {
            await revisions.Approve(station, revision, content, command.EditorId, ct);
        }

        if (!await revisions.TrySave(ct))
        {
            return EditorialResult.Fail(EditorialError.Conflict);
        }

        await (rights.IsModerator
            ? notifications.StationChanged(revision, station.Name, ct)
            : notifications.ProposalSubmitted(revision, station.Name, isNewSite: true, ct));
        return new EditorialResult([], Number: revision.Number, Status: revision.Status, FillingStationId: station.Id);
    }

    /// <summary>Zwei Stationen mit gleichem Namen unterscheidet der Ort, erst dann eine Nummer.</summary>
    private async Task<string> FreeSlug(FillingStationContent content, CancellationToken ct)
    {
        var slug = ReservedSlugs.Avoid(FillingStationRules.SlugOf(content.Name, "station"));
        var taken = (await dbContext.FillingStations.Select(s => s.Slug).ToListAsync(ct)).ToHashSet(StringComparer.Ordinal);
        if (taken.Contains(slug) && !string.IsNullOrWhiteSpace(content.Locality))
        {
            slug = FillingStationRules.SlugOf($"{content.Name} {content.Locality}", slug);
        }

        return FillingStationRules.FreeSlug(slug, taken);
    }
}
