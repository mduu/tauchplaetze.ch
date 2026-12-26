using Tauchplaetze.Core.CrossCutting.Geo;
using Tauchplaetze.Core.Data.Entities;
using Tauchplaetze.Core.Features.FillingStations;

namespace Tauchplaetze.Core.Features.Editorial;

internal static class FillingStationContentMapping
{
    /// <summary>Ohne die Fotos: Ihre Zuordnung steht bei den Medien (<see cref="FillingStationRevisionWriter.WithPhotos"/>).</summary>
    public static FillingStationContent FromEntity(FillingStation station) => FillingStationSnapshot.Normalize(new FillingStationContent(
        station.Name,
        station.Operator,
        station.HasOutdoorFilling,
        station.Access,
        station.MembershipUrl,
        station.Location.Y,
        station.Location.X,
        station.PostalCode,
        station.Locality,
        station.WebsiteUrl,
        station.PriceListUrl,
        station.Phone,
        [.. station.Gases.Select(g => new StationGasContent(g.Gas, [new("de", g.Price), new("en", g.PriceEn), new("fr", g.PriceFr), new("it", g.PriceIt)]))],
        [.. station.Translations.Select(t => new StationTexts(t.Culture, t.FillingHours, t.ShopHours, t.AccessDetails, t.Requirements, t.Instructions, t.Directions, t.IsMachineTranslated))],
        station.SusvAttributionRemoved,
        FillingPlan: station.FillingPlan,
        ShopPlan: station.ShopPlan,
        ContactUrl: station.ContactUrl,
        Email: station.Email));

    /// <summary>Die Kontaktangaben der Station statt jener der Version.</summary>
    public static FillingStationContent WithContactOf(this FillingStationContent content, FillingStation station) =>
        content with { ContactUrl = station.ContactUrl, Email = station.Email, Phone = station.Phone };

    /// <summary>
    /// Kontaktangaben eines Vorschlags bei der Freigabe: Was er gegenüber seiner Basis nicht geändert hat, bleibt auf dem Stand der Station.
    /// So kommt eine inzwischen entfernte Nummer nicht zurück.
    /// </summary>
    public static FillingStationContent WithUnchangedContactOf(this FillingStationContent proposed, FillingStation station, FillingStationContent basis)
    {
        if ((proposed.ContactUrl, proposed.Email, proposed.Phone) == (basis.ContactUrl, basis.Email, basis.Phone))
        {
            return proposed.WithContactOf(station);
        }

        return proposed with
        {
            Email = proposed.Email is not null && proposed.Email == basis.Email ? station.Email : proposed.Email,
            Phone = proposed.Phone is not null && proposed.Phone == basis.Phone ? station.Phone : proposed.Phone,
        };
    }

    public static void ApplyTo(FillingStation station, FillingStationContent proposed)
    {
        var content = FillingStationSnapshot.Normalize(proposed);
        station.Name = content.Name;
        station.Operator = content.Operator;
        station.HasOutdoorFilling = content.HasOutdoorFilling;
        station.Access = content.Access;
        station.MembershipUrl = content.MembershipUrl;
        station.PostalCode = content.PostalCode;
        station.Locality = content.Locality;
        station.WebsiteUrl = content.WebsiteUrl;
        station.PriceListUrl = content.PriceListUrl;
        station.ContactUrl = content.ContactUrl;
        station.Email = content.Email;
        station.Phone = content.Phone;
        station.SusvAttributionRemoved = content.SusvAttributionRemoved;
        station.HeroMediaId = content.HeroMediaId;
        station.FillingPlan = content.FillingPlan;
        station.ShopPlan = content.ShopPlan;
        ApplyLocation(station, content);
        ApplyGases(station, content);
        ApplyTexts(station, content);
    }

    /// <summary>Eine neue Koordinate kann in einem anderen Kanton liegen: Der Kanton wird leer, bis der Job ihn bei swisstopo holt.</summary>
    private static void ApplyLocation(FillingStation station, FillingStationContent content)
    {
        if (!station.Location.IsEmpty
            && FillingStationRules.Coordinate(station.Location.Y) == content.Latitude
            && FillingStationRules.Coordinate(station.Location.X) == content.Longitude)
        {
            return;
        }

        station.Location = GeoPoints.Create(content.Latitude, content.Longitude);
        station.Canton = null;
    }

    private static void ApplyGases(FillingStation station, FillingStationContent content)
    {
        station.Gases.RemoveAll(g => content.Gases.All(c => c.Gas != g.Gas));
        foreach (var source in content.Gases)
        {
            var gas = station.Gases.FirstOrDefault(g => g.Gas == source.Gas);
            if (gas is null)
            {
                gas = new FillingStationGas { StationId = station.Id, Gas = source.Gas };
                station.Gases.Add(gas);
            }

            string? Price(string culture) => source.Prices.FirstOrDefault(p => p.Culture == culture)?.Text;
            gas.Price = Price("de");
            gas.PriceEn = Price("en");
            gas.PriceFr = Price("fr");
            gas.PriceIt = Price("it");
        }
    }

    /// <summary>Die Rows bleiben auch ohne Text: Sie tragen den Text und den Link des SUSV.</summary>
    private static void ApplyTexts(FillingStation station, FillingStationContent content)
    {
        foreach (var culture in station.Translations.Select(t => t.Culture).Union(content.Translations.Select(t => t.Culture)).ToList())
        {
            var row = station.Translations.FirstOrDefault(t => t.Culture == culture);
            if (row is null)
            {
                row = new FillingStationTranslation { StationId = station.Id, Culture = culture };
                station.Translations.Add(row);
            }

            var texts = content.Translations.FirstOrDefault(t => t.Culture == culture);
            row.FillingHours = texts?.FillingHours;
            row.ShopHours = texts?.ShopHours;
            row.AccessDetails = texts?.AccessDetails;
            row.Requirements = texts?.Requirements;
            row.Instructions = texts?.Instructions;
            row.Directions = texts?.Directions;
            row.IsMachineTranslated = texts?.IsMachineTranslated ?? false;
        }
    }
}
