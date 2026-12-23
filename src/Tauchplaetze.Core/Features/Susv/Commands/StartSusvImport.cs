using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Features.Accounts;
using Tauchplaetze.Core.Features.FillingStations.Commands;

namespace Tauchplaetze.Core.Features.Susv.Commands;

/// <summary>
/// «Jetzt abgleichen» auf `/admin/susv`: Einträge und Füllstationen (Story 016), die Füllstationen auch ausserhalb des Tags des Abgleichs.
/// Nur Admins, die nicht gesperrt sind. Jeder der beiden Abgleiche hat einen eigenen Lock.
/// </summary>
public record StartSusvImportCommand(string AdminId);

/// <summary>Ergebnis eines Starts von Hand. Mit <see cref="Error"/> lief nichts.</summary>
public record StartSusvImportResult(AccountError? Error, ImportSusvEntriesResult? Import, ImportSusvFillingStationsResult? Stations = null);

internal class StartSusvImportHandler(
    AccountRoles roles,
    ICommandHandler<SyncSusvCommand, SyncSusvResult> sync)
    : ICommandHandler<StartSusvImportCommand, StartSusvImportResult>
{
    public async Task<StartSusvImportResult> Handle(StartSusvImportCommand command, CancellationToken ct = default)
    {
        var rights = await roles.Of(command.AdminId);
        if (!rights.CanAdminister)
        {
            return new StartSusvImportResult(rights.IsBlocked ? AccountError.Blocked : AccountError.NotAllowed, null);
        }

        var result = await sync.Handle(new SyncSusvCommand(ForceStations: true), ct);
        return new StartSusvImportResult(null, result.Entries, result.Stations);
    }
}
