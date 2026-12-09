namespace Tauchplaetze.Core.Data.Entities;

/// <summary>Summen einer Stunde Schweizer Zeit (Story 012). Ein Besucher zählt in der Stunde seines ersten Aufrufs am Tag.</summary>
internal class UsageHour
{
    public DateOnly Date { get; set; }

    public byte Hour { get; set; }

    public int Visitors { get; set; }

    public int PageViews { get; set; }
}
