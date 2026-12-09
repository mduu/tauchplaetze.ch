namespace Tauchplaetze.Core.Data.Entities;

/// <summary>Pfade mit 404 von Menschen, höchstens 200 pro Tag.</summary>
internal class UsageNotFound
{
    public DateOnly Date { get; set; }

    public required string Path { get; set; }

    public int Hits { get; set; }
}
