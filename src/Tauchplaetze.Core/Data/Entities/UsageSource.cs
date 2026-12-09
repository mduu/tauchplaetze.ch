namespace Tauchplaetze.Core.Data.Entities;

/// <summary>Besucher pro Tag nach Herkunft ihres ersten Aufrufs am Tag.</summary>
internal class UsageSource
{
    public DateOnly Date { get; set; }

    public required string Source { get; set; }

    public int Visitors { get; set; }
}
