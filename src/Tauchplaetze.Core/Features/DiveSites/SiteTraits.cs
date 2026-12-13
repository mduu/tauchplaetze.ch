using Tauchplaetze.Core.Features.DiveSites.Queries;

namespace Tauchplaetze.Core.Features.DiveSites;

/// <summary>Die Eigenschaften eines Platzes für die Filter in Verzeichnis und Gewässer.</summary>
/// <remarks>Steilwand, Wrack, Ausbildung, Fluss und Inklusion kommen aus den Symbolen, damit Filter und Kachel dieselbe Regel haben.</remarks>
internal static class SiteTraits
{
    public static IReadOnlyList<SiteTrait> Of(SiteSymbols symbols, DiveSiteFeatures features)
    {
        var items = symbols.Items;
        var traits = new List<SiteTrait>();
        Add(traits, SiteTrait.Wall, items.Contains(SiteSymbol.Wall));
        Add(traits, SiteTrait.Wreck, items.Contains(SiteSymbol.Wreck));
        Add(traits, SiteTrait.Beginner, symbols.Difficulty == DifficultyBand.Beginner);
        Add(traits, SiteTrait.Training, items.Contains(SiteSymbol.Training));
        Add(traits, SiteTrait.River, items.Contains(SiteSymbol.River));
        Add(traits, SiteTrait.Cave, features.HasFlag(DiveSiteFeatures.Cave));
        Add(traits, SiteTrait.Inclusive, items.Contains(SiteSymbol.Inclusive));
        return traits;
    }

    private static void Add(List<SiteTrait> traits, SiteTrait trait, bool applies)
    {
        if (applies)
        {
            traits.Add(trait);
        }
    }
}
