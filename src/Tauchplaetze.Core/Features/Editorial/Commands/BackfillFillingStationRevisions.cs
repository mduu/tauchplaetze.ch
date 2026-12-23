using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Tauchplaetze.Core.CrossCutting.Locks;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Data;

namespace Tauchplaetze.Core.Features.Editorial.Commands;

/// <summary>
/// Gibt jeder Füllstation ohne Version ihre Version 1 aus dem heutigen Stand (Story 016, «Redaktion»). Läuft beim Start der App, ein zweiter Lauf ändert nichts.
/// Der Lock des Abgleichs mit dem SUSV hält beide auseinander. Ist er besetzt, holt der nächste Start den Rest nach.
/// </summary>
public record BackfillFillingStationRevisionsCommand;

public record BackfillFillingStationRevisionsResult(int Added) : IPublicChange
{
    /// <inheritdoc />
    public bool ChangedPublicPages => false;
}

internal class BackfillFillingStationRevisionsHandler(TauchplaetzeDbContext dbContext, FillingStationRevisionWriter revisions, IRunLock runLock, ILogger<BackfillFillingStationRevisionsHandler> logger)
    : ICommandHandler<BackfillFillingStationRevisionsCommand, BackfillFillingStationRevisionsResult>
{
    public async Task<BackfillFillingStationRevisionsResult> Handle(BackfillFillingStationRevisionsCommand command, CancellationToken ct = default)
    {
        var stations = await dbContext.FillingStations.WithContent().Where(s => !dbContext.FillingStationRevisions.Any(r => r.FillingStationId == s.Id)).ToListAsync(ct);
        if (stations.Count == 0)
        {
            return new BackfillFillingStationRevisionsResult(0);
        }

        await using var acquired = await runLock.TryAcquire(FillingStationRevisionWriter.LockName, ct);
        if (acquired is null)
        {
            logger.LogWarning("Filling stations: {Count} stations without a version, the lock is held", stations.Count);
            return new BackfillFillingStationRevisionsResult(0);
        }

        var added = 0;
        foreach (var station in stations)
        {
            if (await revisions.EnsureFirst(station, ct))
            {
                added++;
            }
        }

        await dbContext.SaveChangesAsync(ct);
        return new BackfillFillingStationRevisionsResult(added);
    }
}
