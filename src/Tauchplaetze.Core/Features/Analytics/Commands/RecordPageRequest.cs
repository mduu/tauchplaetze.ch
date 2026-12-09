using Tauchplaetze.Core.CrossCutting.UseCases;

namespace Tauchplaetze.Core.Features.Analytics.Commands;

/// <summary>Zählt eine Anfrage nach einer öffentlichen Seite im Arbeitsspeicher (Story 011). Schreibt nichts in die Datenbank.</summary>
public record RecordPageRequestCommand(PageRequest Request);

internal class RecordPageRequestHandler(UsageCollector collector, TimeProvider time) : ICommandHandler<RecordPageRequestCommand, Unit>
{
    public Task<Unit> Handle(RecordPageRequestCommand command, CancellationToken ct = default)
    {
        collector.Record(command.Request, time.GetUtcNow());
        return Task.FromResult(Unit.Value);
    }
}
