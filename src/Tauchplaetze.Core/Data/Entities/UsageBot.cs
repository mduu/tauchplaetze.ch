namespace Tauchplaetze.Core.Data.Entities;

/// <summary>Anfragen eines Bots pro Tag auf Seiten mit Status 200.</summary>
internal class UsageBot
{
    public DateOnly Date { get; set; }

    public required string Bot { get; set; }

    public int Hits { get; set; }
}
