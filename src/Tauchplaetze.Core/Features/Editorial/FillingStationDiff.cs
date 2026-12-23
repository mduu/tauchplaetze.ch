using System.Globalization;

namespace Tauchplaetze.Core.Features.Editorial;

/// <summary>Die Felder einer Füllstation für den Vergleich, mit Codes wie `Text.de.FillingHours` und `Price.Nitrox.de`.</summary>
internal static class FillingStationDiff
{
    public static Dictionary<string, string?> Flatten(FillingStationContent content)
    {
        var fields = new Dictionary<string, string?>
        {
            ["Name"] = content.Name,
            ["Operator"] = content.Operator.ToString(),
            ["Access"] = content.Access.ToString(),
            ["HasOutdoorFilling"] = content.HasOutdoorFilling.ToString(),
            ["Location"] = string.Create(CultureInfo.InvariantCulture, $"{content.Latitude:0.00000}, {content.Longitude:0.00000}"),
            ["PostalCode"] = content.PostalCode,
            ["Locality"] = content.Locality,
            ["WebsiteUrl"] = content.WebsiteUrl,
            ["MembershipUrl"] = content.MembershipUrl,
            ["PriceListUrl"] = content.PriceListUrl,
            ["Phone"] = content.Phone,
            ["Gases"] = string.Join(", ", content.Gases.Select(g => g.Gas)),
            ["SusvAttributionRemoved"] = content.SusvAttributionRemoved ? bool.TrueString : null,
        };

        foreach (var (gas, price) in content.Gases.SelectMany(g => g.Prices.Select(p => (g.Gas, p))))
        {
            fields[$"Price.{gas}.{price.Culture}"] = price.Text;
        }

        foreach (var text in content.Translations)
        {
            fields[$"Text.{text.Culture}.FillingHours"] = text.FillingHours;
            fields[$"Text.{text.Culture}.ShopHours"] = text.ShopHours;
            fields[$"Text.{text.Culture}.AccessDetails"] = text.AccessDetails;
            fields[$"Text.{text.Culture}.Requirements"] = text.Requirements;
            fields[$"Text.{text.Culture}.Instructions"] = text.Instructions;
            fields[$"Text.{text.Culture}.Directions"] = text.Directions;
        }

        foreach (var (use, index) in content.MediaList.Select((m, i) => (m, i + 1)))
        {
            fields[$"Media.{index}.Photo"] = use.MediaId.ToString();
            fields[$"Media.{index}.Section"] = use.Section.ToString();
        }

        fields["HeroMediaId"] = content.HeroMediaId?.ToString();
        return fields.Where(f => !string.IsNullOrWhiteSpace(f.Value)).ToDictionary(f => f.Key, f => f.Value);
    }
}
