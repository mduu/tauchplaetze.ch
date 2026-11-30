using Tauchplaetze.Core.Features.Jobs;

namespace Tauchplaetze.Core.Data.Entities;

/// <summary>Ein Lauf eines Jobs mit Arbeit (`datastructure.md`, «JobRuns»). Läufe ohne Arbeit und die Prognose (eigene Tabelle) fehlen.</summary>
internal class JobRun
{
    public long Id { get; set; }

    public JobName Job { get; set; }

    public DateTimeOffset StartedAt { get; set; }

    public DateTimeOffset FinishedAt { get; set; }

    public JobOutcome Outcome { get; set; }

    /// <summary>Zähler als JSON, z.B. <c>{"checked":5,"ready":2}</c>.</summary>
    public string Counters { get; set; } = "{}";

    public string? Error { get; set; }
}
