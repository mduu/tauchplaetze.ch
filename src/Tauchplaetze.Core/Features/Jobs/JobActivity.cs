using System.Collections.Concurrent;

namespace Tauchplaetze.Core.Features.Jobs;

/// <summary>Laufende Jobs und ihr letzter Start, nur im Speicher dieses Prozesses (wie <c>ForecastProgress</c>). Nach einem Neustart leer.</summary>
internal sealed class JobActivity
{
    private readonly ConcurrentDictionary<JobName, State> jobs = new();

    public void Begin(JobName job, DateTimeOffset at) => jobs[job] = new State(at, at);

    public void End(JobName job) => jobs.AddOrUpdate(job, _ => new State(null, null), (_, s) => s with { RunningSince = null });

    public State? Of(JobName job) => jobs.GetValueOrDefault(job);

    /// <summary><see cref="RunningSince"/>: läuft gerade. <see cref="LastStartedAt"/>: auch Läufe ohne Arbeit.</summary>
    public record State(DateTimeOffset? RunningSince, DateTimeOffset? LastStartedAt);
}
