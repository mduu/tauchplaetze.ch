using Tauchplaetze.Core.CrossCutting.UseCases;

namespace Tauchplaetze.Core.Features.Analytics.Commands;

/// <summary>Zählt eine Antwort der App für die Fehlerquote im Arbeitsspeicher (Story 012). Schreibt nichts in die Datenbank.</summary>
public record RecordResponseCommand(int StatusCode);

internal class RecordResponseHandler(UsageCollector collector, TimeProvider time) : ICommandHandler<RecordResponseCommand, Unit>
{
    public Task<Unit> Handle(RecordResponseCommand command, CancellationToken ct = default)
    {
        collector.RecordResponse(command.StatusCode, time.GetUtcNow());
        return Task.FromResult(Unit.Value);
    }
}
