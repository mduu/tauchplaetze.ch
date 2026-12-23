using System.Text.RegularExpressions;
using Tauchplaetze.Core.CrossCutting.Geo;
using Tauchplaetze.Core.Features.DiveSites;
using Tauchplaetze.Core.Features.Media;

namespace Tauchplaetze.Core.Features.Editorial;

internal static partial class ContentValidation
{
    public static IReadOnlyList<EditorialError> Errors(DiveSiteContent content, bool waterBodyExists)
    {
        var errors = new List<EditorialError>();
        if (string.IsNullOrWhiteSpace(content.Name) || content.Name.Trim().Length > 120)
        {
            errors.Add(EditorialError.InvalidName);
        }

        if (!waterBodyExists)
        {
            errors.Add(EditorialError.UnknownWaterBody);
        }

        if (!InSwitzerland(content.Latitude, content.Longitude) || content.EntryPointList.Any(e => !InSwitzerland(e.Latitude, e.Longitude)))
        {
            errors.Add(EditorialError.LocationOutsideSwitzerland);
        }

        byte?[] ratings = [content.DifficultyRating, content.WallRating, content.MarineLifeRating, content.WrecksRating, content.CurrentRating, content.SurroundingsRating];
        if (ratings.Any(r => r is < 1 or > 5))
        {
            errors.Add(EditorialError.InvalidRating);
        }

        if (!SlugPattern().IsMatch(content.Slug) || content.Slug.Length > 120 || ReservedSlugs.All.Contains(content.Slug))
        {
            errors.Add(EditorialError.InvalidSlug);
        }

        if (OtherNames.AreInvalid(content.Name, content.OtherNameList))
        {
            errors.Add(EditorialError.InvalidOtherNames);
        }

        if (content.NoticeList.Any(IsInvalid))
        {
            errors.Add(EditorialError.InvalidNotice);
        }

        if (HasInvalidMedia(content))
        {
            errors.Add(EditorialError.InvalidMedia);
        }

        if (content.SketchList.Count > SketchRules.MaxFeatures
            || content.SketchList.DistinctBy(f => f.Id).Count() != content.SketchList.Count
            || content.SketchList.Any(f => IsInvalid(f, content)))
        {
            errors.Add(EditorialError.InvalidSketch);
        }

        if (content.Discharge is { } discharge && !(discharge.LowFrom > 0 && discharge.LowFrom < discharge.MediumFrom
                && discharge.MediumFrom < discharge.StrongFrom && discharge.StrongFrom <= MaxDischarge))
        {
            errors.Add(EditorialError.InvalidDischargeThresholds);
        }

        if (!string.IsNullOrWhiteSpace(content.InflowStationOverride) && !StationPattern().IsMatch(content.InflowStationOverride.Trim()))
        {
            errors.Add(EditorialError.InvalidStation);
        }

        return errors;
    }

    private static bool IsInvalid(NoticeContent notice) =>
        string.IsNullOrWhiteSpace(notice.Texts.FirstOrDefault(t => t.Culture == "de")?.Text)
        || notice.Texts.Any(t => t.Text?.Trim().Length > NoticeRules.TextLength)
        || notice is { RecursYearly: true } and ({ ValidFrom: null } or { ValidUntil: null })
        || notice is { RecursYearly: false, ValidFrom: { } from, ValidUntil: { } until } && until < from;

    private static bool HasInvalidMedia(DiveSiteContent content) =>
        content.MediaList.DistinctBy(m => m.MediaId).Count() != content.MediaList.Count
        || content.HeroMediaId is { } hero && content.MediaList.All(m => m.MediaId != hero)
        || content.MediaList.Any(m => !MediaSections.OfDiveSites.Contains(m.Section)
            || m.Section != MediaSection.EntryPoint && m.EntryPointId is not null
            || m.EntryPointId is { } entry && content.EntryPointList.All(e => e.Id != entry));

    private static bool IsInvalid(SketchFeature feature, DiveSiteContent content) =>
        !Enum.IsDefined(feature.Kind)
        || feature.Texts.Any(t => !Cultures.Contains(t.Culture))
        || feature.Kind.ShapeOf() switch
        {
            SketchShape.Point => feature.Points.Count != 1,
            SketchShape.Line => feature.Points.Count is < 2 or > SketchRules.MaxPoints,
            _ => feature.Points.Count is < 3 or > SketchRules.MaxPoints,
        }
        || feature.Points.Any(p => Distance.Km(GeoPoints.Create(content.Latitude, content.Longitude), GeoPoints.Create(p.Latitude, p.Longitude)) * 1000 > SketchRules.MaxDistanceMeters)
        || feature.Depth is < 0 or > SketchRules.MaxDepth
        || feature.Texts.Any(t => t.Label?.Trim().Length > SketchRules.LabelLength);

    /// <remarks>Grob die Landesgrenze mit etwas Rand, damit Plätze an der Grenze (Bodensee, Genfersee, Rhein bei Basel) gelten.</remarks>
    public static bool InSwitzerland(double latitude, double longitude) => latitude is >= 45.7 and <= 47.9 && longitude is >= 5.8 and <= 10.6;

    private const decimal MaxDischarge = 100_000;

    private static readonly HashSet<string> Cultures = ["de", "en", "fr", "it"];

    [GeneratedRegex("^[a-z0-9]+(-[a-z0-9]+)*$")]
    private static partial Regex SlugPattern();

    [GeneratedRegex("^[0-9]{4}$")]
    private static partial Regex StationPattern();
}
