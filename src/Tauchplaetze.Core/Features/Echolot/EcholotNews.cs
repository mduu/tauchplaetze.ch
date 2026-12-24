using System.Text.Json;

namespace Tauchplaetze.Core.Features.Echolot;

/// <summary>Eine neue Funktion aus `news.json`: Tag und Titel mit Text pro Sprache (AGENTS.md, «News on the Echolot Page»).</summary>
/// <param name="Id">Kurzer Schlüssel für Instagram (Story 010). Nur Einträge mit <c>id</c> erscheinen dort.</param>
/// <param name="Instagram"><c>false</c>: Der Eintrag erscheint nicht auf Instagram.</param>
/// <param name="Screenshot">Seite für den Screenshot, den die CI nach dem Deployment macht.</param>
internal record NewsItem(DateOnly Date, IReadOnlyDictionary<string, NewsText> Texts, string? Id = null, bool Instagram = true, NewsScreenshot? Screenshot = null)
{
    /// <summary>Der Text in der Sprache, sonst auf Deutsch.</summary>
    public NewsText In(string culture) => Texts.TryGetValue(culture, out var text) ? text : Texts["de"];
}

internal record NewsText(string Title, string Text);

/// <param name="Path">Seite ohne Host, etwa <c>/de/tauchplaetze/…</c>.</param>
/// <param name="Selector">CSS-Selektor des Bereichs, ohne: die sichtbare Seite.</param>
/// <param name="Click">Vorher anklicken, etwa den Sticker «3D».</param>
/// <param name="Ready">Erst aufnehmen, wenn dieses Element da ist, etwa die versteckte Ladeanzeige.</param>
/// <param name="Center">Nur die Mitte des Bereichs im Format des Posts, etwa bei einer hohen Karte.</param>
/// <param name="Width">Breite der Seite in Pixeln, ohne: Handybreite. Für breite Bereiche, etwa einen See im Querformat.</param>
internal record NewsScreenshot(string Path, string? Selector = null, string? Click = null, string? Ready = null, bool Center = false, int? Width = null);

/// <summary>Die Neuigkeiten für die Seite Echolot und für Instagram. Tests setzen eigene ein.</summary>
internal interface IEcholotNews
{
    IReadOnlyList<NewsItem> All { get; }
}

internal class EmbeddedEcholotNews : IEcholotNews
{
    public IReadOnlyList<NewsItem> All => EcholotNews.All;
}

/// <summary>Liest die Neuigkeiten aus der eingebetteten Datei `Features/Echolot/news.json`.</summary>
internal static class EcholotNews
{
    private const string ResourceName = "Tauchplaetze.Echolot.news.json";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private static readonly Lazy<IReadOnlyList<NewsItem>> Items = new(Read);

    public static IReadOnlyList<NewsItem> All => Items.Value;

    private static IReadOnlyList<NewsItem> Read()
    {
        using var stream = typeof(EcholotNews).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"Ressource {ResourceName} fehlt.");
        return JsonSerializer.Deserialize<List<NewsItem>>(stream, JsonOptions) ?? [];
    }
}
