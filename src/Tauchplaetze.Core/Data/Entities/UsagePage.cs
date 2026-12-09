using Tauchplaetze.Core.Features.Analytics;

namespace Tauchplaetze.Core.Data.Entities;

/// <summary>Aufrufe einer Seite pro Tag und Sprache. <see cref="Key"/> ist der Slug bei Platz und Gewässer, sonst leer.</summary>
internal class UsagePage
{
    public DateOnly Date { get; set; }

    public PageKind Kind { get; set; }

    public string Key { get; set; } = "";

    public string Language { get; set; } = "";

    public int Views { get; set; }
}
