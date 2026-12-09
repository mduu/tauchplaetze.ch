namespace Tauchplaetze.Core.Data.Entities;

/// <summary>Besucher einer Stunde Schweizer Zeit nach Herkunft ihres ersten Aufrufs am Tag (Story 012).</summary>
internal class UsageHourSource
{
    public DateOnly Date { get; set; }

    public byte Hour { get; set; }

    public required string Source { get; set; }

    public int Visitors { get; set; }
}
