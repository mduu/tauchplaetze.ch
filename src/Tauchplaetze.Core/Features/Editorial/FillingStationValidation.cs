using System.Text.RegularExpressions;
using Tauchplaetze.Core.Features.FillingStations;
using Tauchplaetze.Core.Features.Media;

namespace Tauchplaetze.Core.Features.Editorial;

internal static partial class FillingStationValidation
{
    public const int MaxTextLength = FillingStationRules.TextLength;

    public const int MaxPriceLength = FillingStationRules.PriceLength;

    private static readonly HashSet<string> Cultures = ["de", "en", "fr", "it"];

    public static IReadOnlyList<EditorialError> Errors(FillingStationContent content)
    {
        var errors = new List<EditorialError>();
        if (string.IsNullOrWhiteSpace(content.Name) || content.Name.Trim().Length > FillingStationRules.NameLength)
        {
            errors.Add(EditorialError.InvalidName);
        }

        if (!ContentValidation.InSwitzerland(content.Latitude, content.Longitude))
        {
            errors.Add(EditorialError.LocationOutsideSwitzerland);
        }

        if (new[] { content.WebsiteUrl, content.PriceListUrl, content.MembershipUrl, content.ContactUrl }.Any(IsInvalidLink))
        {
            errors.Add(EditorialError.InvalidLink);
        }

        if (HasInvalidContact(content))
        {
            errors.Add(EditorialError.InvalidContact);
        }

        if (HasInvalidMedia(content))
        {
            errors.Add(EditorialError.InvalidMedia);
        }

        if (!OpeningHoursRules.IsValid(content.FillingPlan) || !OpeningHoursRules.IsValid(content.ShopPlan))
        {
            errors.Add(EditorialError.InvalidOpeningHours);
        }

        if (HasInvalidDetails(content))
        {
            errors.Add(EditorialError.InvalidStationDetails);
        }

        return errors;
    }

    /// <summary>Neue oder geänderte Angaben zu E-Mail und Telefon brauchen eine Bestätigung, unveränderte und entfernte nicht.</summary>
    public static bool NeedsContactConfirmation(FillingStationContent content, FillingStationContent? current)
    {
        var (proposed, published) = (FillingStationSnapshot.Normalize(content), current is null ? null : FillingStationSnapshot.Normalize(current));
        return (proposed.Email is not null && proposed.Email != published?.Email)
               || (proposed.Phone is not null && proposed.Phone != published?.Phone);
    }

    private static bool HasInvalidContact(FillingStationContent content)
    {
        var hasEmail = !string.IsNullOrWhiteSpace(content.Email);
        return (hasEmail && (IsTooLong(content.Email, FillingStationRules.EmailLength) || !Email().IsMatch(content.Email!.Trim())))
               || (!string.IsNullOrWhiteSpace(content.ContactUrl) && (hasEmail || !string.IsNullOrWhiteSpace(content.Phone)));
    }

    [GeneratedRegex(@"\A[A-Za-z0-9._+-]+@[A-Za-z0-9-]+(\.[A-Za-z0-9-]+)+\z")]
    private static partial Regex Email();

    /// <summary>Links stehen öffentlich auf der Seite: nur absolute Adressen mit http oder https, ohne Benutzername.</summary>
    private static bool IsInvalidLink(string? url) =>
        !string.IsNullOrWhiteSpace(url)
        && (url.Trim().Length > FillingStationRules.UrlLength
            || !Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp)
            || uri.UserInfo.Length > 0);

    private static bool HasInvalidMedia(FillingStationContent content) =>
        content.MediaList.DistinctBy(m => m.MediaId).Count() != content.MediaList.Count
        || (content.HeroMediaId is { } hero && content.MediaList.All(m => m.MediaId != hero))
        || content.MediaList.Any(m => !MediaSections.OfFillingStations.Contains(m.Section) || m.EntryPointId is not null);

    private static bool HasInvalidDetails(FillingStationContent content) =>
        !Enum.IsDefined(content.Operator)
        || !Enum.IsDefined(content.Access)
        || IsTooLong(content.PostalCode, FillingStationRules.PostalCodeLength)
        || IsTooLong(content.Locality, FillingStationRules.LocalityLength)
        || IsTooLong(content.Phone, FillingStationRules.PhoneLength)
        || content.Gases.Any(g => !Enum.IsDefined(g.Gas) || HasInvalidCultures(g.Prices.Select(p => p.Culture)) || g.Prices.Any(p => IsTooLong(p.Text, MaxPriceLength)))
        || content.Gases.DistinctBy(g => g.Gas).Count() != content.Gases.Count
        || HasInvalidCultures(content.Translations.Select(t => t.Culture))
        || content.Translations.Any(t => new[] { t.FillingHours, t.ShopHours, t.AccessDetails, t.Requirements, t.Instructions, t.Directions }.Any(text => IsTooLong(text, MaxTextLength)));

    private static bool HasInvalidCultures(IEnumerable<string> cultures)
    {
        var list = cultures.ToList();
        return list.Any(c => !Cultures.Contains(c)) || list.Distinct().Count() != list.Count;
    }

    private static bool IsTooLong(string? text, int length) => text?.Trim().Length > length;
}
