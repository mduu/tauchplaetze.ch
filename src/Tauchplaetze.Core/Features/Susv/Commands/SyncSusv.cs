using System.Runtime.ExceptionServices;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Tauchplaetze.Core.CrossCutting.UseCases;

namespace Tauchplaetze.Core.Features.Susv.Commands;

/// <summary>
/// Gleicht Einträge und Füllstationen (Story 016) mit dem SUSV ab, für den täglichen Job und «Jetzt abgleichen».
/// Jeder Import läuft in einem eigenen Scope: Scheitert der Import der Einträge, bleiben seine halben Änderungen
/// beim Abgleich der Füllstationen nicht im Change Tracker. Der Abgleich der Füllstationen läuft trotzdem, danach kommt die Exception.
/// </summary>
public record SyncSusvCommand(bool ForceStations = false);

public record SyncSusvResult(ImportSusvEntriesResult Entries, ImportSusvFillingStationsResult Stations) : IPublicChange
{
    /// <inheritdoc />
    /// <remarks>Jeder Import der Einträge ändert das Echolot: Es zeigt die Zeit des letzten Abgleichs.</remarks>
    public bool ChangedPublicPages => !Entries.Locked || Stations.ChangedPublicPages;
}

internal class SyncSusvHandler(IServiceScopeFactory scopes, ILogger<SyncSusvHandler> logger) : ICommandHandler<SyncSusvCommand, SyncSusvResult>
{
    public async Task<SyncSusvResult> Handle(SyncSusvCommand command, CancellationToken ct = default)
    {
        ImportSusvEntriesResult? entries = null;
        ExceptionDispatchInfo? entriesError = null;
        try
        {
            entries = await Run<ImportSusvEntriesCommand, ImportSusvEntriesResult>(new ImportSusvEntriesCommand(), ct);
            logger.LogInformation("SUSV import: {Entries} entries, {New} new, {Changed} changed, {Removed} removed, {FailedTopics} topics failed, locked {Locked}",
                entries.Entries, entries.New, entries.Changed, entries.Removed, entries.FailedTopics, entries.Locked);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "SUSV import failed, filling stations still run");
            entriesError = ExceptionDispatchInfo.Capture(ex);
        }

        var stations = await Run<ImportSusvFillingStationsCommand, ImportSusvFillingStationsResult>(new ImportSusvFillingStationsCommand(command.ForceStations), ct);
        logger.LogInformation("SUSV filling stations: {Stations} stations, {New} new, {Removed} removed, {Unreadable} unreadable, failed {Failed}, not due {NotDue}, locked {Locked}",
            stations.Stations, stations.New, stations.Removed, stations.Unreadable, stations.Failed, stations.NotDue, stations.Locked);
        entriesError?.Throw();
        return new SyncSusvResult(entries!, stations);
    }

    private async Task<TResult> Run<TCommand, TResult>(TCommand command, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ICommandHandler<TCommand, TResult>>().Handle(command, ct);
    }
}
