using Tauchplaetze.Core.Features.Editorial;
using Tauchplaetze.Core.Features.FillingStations;
using Tauchplaetze.Core.Features.Translations;
using Tauchplaetze.Core.Features.Translations.Commands;
using Tauchplaetze.Web.CrossCutting.Localization;
using Tauchplaetze.Web.Features.Editorial;

namespace Tauchplaetze.Web.Features.FillingStations;

/// <summary>Bearbeitbarer Inhalt einer Füllstation. Öffentlich, weil <see cref="StationFields"/> ihn als Parameter bekommt.</summary>
public class StationForm : IPhotoForm
{
    public string? Name { get; set; }

    public FillingStationOperator Operator { get; set; } = FillingStationOperator.Shop;

    public FillingStationAccess Access { get; set; } = FillingStationAccess.Unknown;

    public bool HasOutdoorFilling { get; set; }

    public double? Latitude { get; set; }

    public double? Longitude { get; set; }

    public string? PostalCode { get; set; }

    public string? Locality { get; set; }

    public string? WebsiteUrl { get; set; }

    public string? MembershipUrl { get; set; }

    public string? PriceListUrl { get; set; }

    /// <summary>Der Kontakt läuft über E-Mail oder Telefon statt über einen Link.</summary>
    public bool UsesDirectContact { get; set; }

    public string? ContactUrl { get; set; }

    public string? Email { get; set; }

    public string? Phone { get; set; }

    /// <summary>Der Betreiber veröffentlicht E-Mail und Telefon selbst.</summary>
    public bool ConfirmsContact { get; set; }

    public HashSet<FillingGas> Gases { get; } = [];

    public Dictionary<string, StationTextForm> Texts { get; } = Languages.All.ToDictionary(l => l, _ => new StationTextForm());

    public HoursForm FillingPlan { get; private init; } = new();

    public HoursForm ShopPlan { get; private init; } = new();

    public List<MediaUseForm> Media { get; } = [];

    public Guid? HeroMediaId { get; set; }

    public string? Comment { get; set; }

    /// <summary>Preise und Zeiten sind mit dieser Änderung geprüft.</summary>
    public bool ConfirmsCheck { get; set; }

    private bool susvAttributionRemoved;

    public static StationForm From(FillingStationContent content)
    {
        var form = new StationForm
        {
            Name = content.Name,
            Operator = content.Operator,
            Access = content.Access,
            HasOutdoorFilling = content.HasOutdoorFilling,
            Latitude = content.Latitude,
            Longitude = content.Longitude,
            PostalCode = content.PostalCode,
            Locality = content.Locality,
            WebsiteUrl = content.WebsiteUrl,
            MembershipUrl = content.MembershipUrl,
            PriceListUrl = content.PriceListUrl,
            UsesDirectContact = content.Email is not null || content.Phone is not null,
            ContactUrl = content.ContactUrl,
            Email = content.Email,
            Phone = content.Phone,
            HeroMediaId = content.HeroMediaId,
            FillingPlan = HoursForm.From(content.FillingPlan),
            ShopPlan = HoursForm.From(content.ShopPlan),
            susvAttributionRemoved = content.SusvAttributionRemoved,
        };
        form.Media.AddRange(content.MediaList.Select(m => new MediaUseForm { MediaId = m.MediaId, Section = m.Section }));
        foreach (var texts in content.Translations.Where(t => form.Texts.ContainsKey(t.Culture)))
        {
            form.Texts[texts.Culture].Take(texts);
        }

        foreach (var gas in content.Gases)
        {
            form.Gases.Add(gas.Gas);
            foreach (var price in gas.Prices.Where(p => form.Texts.ContainsKey(p.Culture)))
            {
                form.Texts[price.Culture].Prices[gas.Gas] = price.Text;
            }
        }

        return form;
    }

    /// <summary>Texte und Preise, die gerade nicht sichtbar sind (Zeiten des Shops ohne Shop, Preise abgewählter Gase, die andere Art von Kontakt), gehen nicht mit.</summary>
    public FillingStationContent ToContent() => new(
        Name ?? "",
        Operator,
        HasOutdoorFilling,
        Access,
        WithScheme(MembershipUrl),
        Latitude ?? 0,
        Longitude ?? 0,
        PostalCode,
        Locality,
        WithScheme(WebsiteUrl),
        WithScheme(PriceListUrl),
        UsesDirectContact ? Phone : null,
        [.. Gases.Order().Select(g => new StationGasContent(g, [.. Texts.Select(t => new StationPriceText(t.Key, t.Value.Prices.GetValueOrDefault(g)))]))],
        [.. Texts.Select(t => t.Value.ToContent(t.Key) is var texts && Operator == FillingStationOperator.Shop ? texts : texts with { ShopHours = null })],
        susvAttributionRemoved,
        [.. Media.Select(m => new MediaUse(m.MediaId, m.Section))],
        HeroMediaId,
        FillingPlan.ToContent(),
        Operator == FillingStationOperator.Shop ? ShopPlan.ToContent() : null,
        UsesDirectContact ? null : WithScheme(ContactUrl),
        UsesDirectContact ? Email : null);

    public bool HasText(string language) => Texts[language].HasText(Gases);

    public async Task<TranslationError?> Translate(string userId, string source, string target, Func<TranslateStationTextsCommand, Task<StationTranslationResult>> run)
    {
        var content = ToContent();
        var prices = content.Gases.Select(g => (g.Gas, g.Prices.First(p => p.Culture == source).Text)).Where(p => !string.IsNullOrWhiteSpace(p.Text)).ToDictionary(p => p.Gas.ToString(), p => p.Text!);
        var result = await run(new TranslateStationTextsCommand(userId, content.Translations.First(t => t.Culture == source), prices, target));
        if (result.Texts is { } texts)
        {
            Texts[target].Take(texts);
            foreach (var (gas, price) in result.Prices)
            {
                Texts[target].Prices[Enum.Parse<FillingGas>(gas)] = price;
            }
        }

        return result.Error;
    }

    /// <summary>Viele tippen «www.beispiel.ch». Gespeichert wird immer eine ganze Adresse.</summary>
    private static string? WithScheme(string? url) =>
        string.IsNullOrWhiteSpace(url) ? null : url.Contains("://", StringComparison.Ordinal) || url.Contains(':', StringComparison.Ordinal) ? url.Trim() : $"https://{url.Trim()}";
}

/// <summary>Texte und Preise einer Füllstation in einer Sprache.</summary>
public class StationTextForm
{
    public string? FillingHours { get; set; }

    public string? ShopHours { get; set; }

    public string? AccessDetails { get; set; }

    public string? Requirements { get; set; }

    public string? Instructions { get; set; }

    public string? Directions { get; set; }

    public Dictionary<FillingGas, string?> Prices { get; } = [];

    private bool isMachineTranslated;

    public bool HasText(IReadOnlySet<FillingGas> gases) =>
        new[] { FillingHours, ShopHours, AccessDetails, Requirements, Instructions, Directions }.Concat(Prices.Where(p => gases.Contains(p.Key)).Select(p => p.Value)).Any(t => !string.IsNullOrWhiteSpace(t));

    public void Take(StationTexts texts)
    {
        FillingHours = texts.FillingHours;
        ShopHours = texts.ShopHours;
        AccessDetails = texts.AccessDetails;
        Requirements = texts.Requirements;
        Instructions = texts.Instructions;
        Directions = texts.Directions;
        isMachineTranslated = texts.IsMachineTranslated;
    }

    public StationTexts ToContent(string culture) => new(culture, FillingHours, ShopHours, AccessDetails, Requirements, Instructions, Directions, isMachineTranslated);
}
