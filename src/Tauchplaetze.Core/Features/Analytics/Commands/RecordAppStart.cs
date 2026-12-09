using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Data;
using Tauchplaetze.Core.Data.Entities;

namespace Tauchplaetze.Core.Features.Analytics.Commands;

/// <summary>Vermerkt einen Start der App für die Marker auf der Zeitachse (Story 012).</summary>
public record RecordAppStartCommand(string? Commit);

internal class RecordAppStartHandler(TauchplaetzeDbContext dbContext, TimeProvider time) : ICommandHandler<RecordAppStartCommand, Unit>
{
    public async Task<Unit> Handle(RecordAppStartCommand command, CancellationToken ct = default)
    {
        dbContext.AppStarts.Add(new AppStart { StartedAt = time.GetUtcNow(), Commit = command.Commit });
        await dbContext.SaveChangesAsync(ct);
        return Unit.Value;
    }
}
