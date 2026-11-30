using Tauchplaetze.Core.CrossCutting.UseCases;

namespace Tauchplaetze.Core.Features.Jobs.Commands;

/// <summary>Meldet den Start eines Laufs. Nur im Speicher: Die Plattform zeigt den Job als «läuft». Gibt die Startzeit zurück.</summary>
public record BeginJobRunCommand(JobName Job);

internal class BeginJobRunHandler(JobActivity activity, TimeProvider time) : ICommandHandler<BeginJobRunCommand, DateTimeOffset>
{
    public Task<DateTimeOffset> Handle(BeginJobRunCommand command, CancellationToken ct = default)
    {
        var now = time.GetUtcNow();
        activity.Begin(command.Job, now);
        return Task.FromResult(now);
    }
}
