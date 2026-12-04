using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Tauchplaetze.Core.CrossCutting.Time;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Data;
using Tauchplaetze.Core.Data.Entities;
using Tauchplaetze.Core.Features.Forecasts;
using Tauchplaetze.Core.Features.Forecasts.Queries;
using Tauchplaetze.Core.Features.Media;

namespace Tauchplaetze.Core.Features.Social.Commands;

/// <summary>
/// Postet die Story «Bester Platz heute» und am Freitag den Ausblick aufs Wochenende (Story 009).
/// Pro Tag und Art höchstens ein Post: Ein zweiter Lauf am selben Tag postet nichts mehr.
/// </summary>
public record PublishInstagramCommand(SocialTexts Texts);

/// <summary>Die Texte aus den Ressourcen (Keys <c>Social_*</c> in `ForecastStrings`) in der Sprache des Kontos, mit den Platzhaltern der <c>.resx</c>.</summary>
/// <param name="ShortReasons">Kurze Gründe nach Code, etwa «ruhig».</param>
public record SocialTexts(
    string Culture,
    string StoryLabel,
    string WeekendLabel,
    string WeekendDays,
    string WeekendTitle,
    string Water,
    string ThermoclineLabel,
    string Wind,
    string WindValue,
    string Thermocline,
    string ThermoclineUndetermined,
    string Mixed,
    string BelowClearer,
    string WeekendDetails,
    string Photo,
    string AllSites,
    string Disclaimer,
    string Caption,
    string CaptionLine,
    IReadOnlyDictionary<ReasonCode, string> ShortReasons);

/// <summary>Was der Lauf gepostet hat.</summary>
public record PublishInstagramResult(int Posted, int Skipped, string? Error = null);

internal class PublishInstagramHandler(
    IQueryHandler<GetBestSitesQuery, BestSites> bestSites,
    TauchplaetzeDbContext dbContext,
    IMediaStore media,
    SocialImageRenderer renderer,
    ISocialImageStore images,
    InstagramTokens tokens,
    InstagramClient instagram,
    IOptions<InstagramOptions> options,
    TimeProvider time,
    ILogger<PublishInstagramHandler> logger) : ICommandHandler<PublishInstagramCommand, PublishInstagramResult>
{
    private const int PhotoWidth = 1600;

    public async Task<PublishInstagramResult> Handle(PublishInstagramCommand command, CancellationToken ct = default)
    {
        if (!options.Value.IsActive)
        {
            return new PublishInstagramResult(0, 0);
        }

        var today = SwissTime.Today(time);
        var due = await Due(today, ct);
        if (due.Count == 0)
        {
            return new PublishInstagramResult(0, 0);
        }

        var token = await tokens.Current(ct);
        var posted = 0;
        var skipped = 0;
        foreach (var kind in due)
        {
            var post = kind == SocialPostKind.Story ? await Story(command.Texts, today, ct) : await Weekend(command.Texts, today, ct);
            if (post is null)
            {
                skipped++;
                continue;
            }

            try
            {
                var url = await images.Save(today, kind, post.Jpeg, ct);
                var id = await instagram.Publish(token!, url, kind, post.Caption, ct);
                dbContext.SocialPosts.Add(new SocialPost { Date = today, Kind = kind, DiveSiteSlugs = string.Join(',', post.Slugs), ExternalId = id, PostedAt = time.GetUtcNow() });
                await dbContext.SaveChangesAsync(ct);
                posted++;
                logger.LogInformation("Instagram {Kind} posted for {Sites}", kind, string.Join(',', post.Slugs));
            }
            catch (Exception ex) when (ex is InstagramException or HttpRequestException)
            {
                logger.LogWarning(ex, "Instagram {Kind} failed, next run retries", kind);
                return new PublishInstagramResult(posted, skipped, ex.Message);
            }
        }

        await images.DeleteOlderThan(time.GetUtcNow(), ct);
        return new PublishInstagramResult(posted, skipped);
    }

    private async Task<List<SocialPostKind>> Due(DateOnly today, CancellationToken ct)
    {
        var done = await dbContext.SocialPosts.AsNoTracking().Where(p => p.Date == today).Select(p => p.Kind).ToListAsync(ct);
        var kinds = SocialRules.IsWeekendPostDay(today) ? new[] { SocialPostKind.Story, SocialPostKind.Weekend } : [SocialPostKind.Story];
        return [.. kinds.Except(done)];
    }

    private async Task<RenderedPost?> Story(SocialTexts texts, DateOnly today, CancellationToken ct)
    {
        var day = await bestSites.Handle(new GetBestSitesQuery(texts.Culture, today), ct);
        if (SocialRules.StoryPick(day) is not { } site)
        {
            logger.LogInformation("No site with index {Min} today, no Instagram story", SocialRules.MinIndex);
            return null;
        }

        var culture = CultureInfo.GetCultureInfo(texts.Culture);
        var photo = await LoadHeroPhoto(site.Slug, ct);
        var values = new List<ImageValue>();
        if (site.SurfaceTemperature is { } surface)
        {
            values.Add(new ImageValue(texts.Water, $"{surface.ToString("0.0", CultureInfo.InvariantCulture)} °C"));
        }

        if (Thermocline(site) is { } thermocline)
        {
            values.Add(new ImageValue(texts.ThermoclineLabel, thermocline, Signal: true));
        }

        if (site.WindBeaufort is { } wind)
        {
            values.Add(new ImageValue(texts.Wind, string.Format(culture, texts.WindValue, wind)));
        }

        var image = new StoryImage(
            string.Format(culture, texts.StoryLabel, $"{Weekday(today, culture)} {today:dd.MM.}"),
            site.Name,
            Place(site),
            site.DiveIndex,
            photo?.Content,
            photo is null ? null : string.Format(culture, texts.Photo, photo.Photographer),
            values,
            CrossSection(site, texts, culture),
            string.Join(" · ", site.Reasons.Select(r => texts.ShortReasons.GetValueOrDefault(r)).OfType<string>().Distinct()),
            texts.AllSites);
        return new RenderedPost(renderer.Story(image), null, [site.Slug]);
    }

    private async Task<RenderedPost?> Weekend(SocialTexts texts, DateOnly today, CancellationToken ct)
    {
        var saturday = today.AddDays(1);
        var days = new List<BestSites>();
        foreach (var date in new[] { saturday, saturday.AddDays(1) })
        {
            var day = await bestSites.Handle(new GetBestSitesQuery(texts.Culture, date), ct);
            if (day.Date == date)
            {
                days.Add(day);
            }
        }

        var picks = SocialRules.WeekendPicks(days);
        if (picks.Count == 0)
        {
            logger.LogInformation("No site with index {Min} at the weekend, no Instagram post", SocialRules.MinIndex);
            return null;
        }

        var culture = CultureInfo.GetCultureInfo(texts.Culture);
        var sunday = saturday.AddDays(1);
        var daysText = string.Format(culture, texts.WeekendDays, $"{Weekday(saturday, culture)} {saturday:dd.}", $"{Weekday(sunday, culture)} {sunday:dd.MM.}");
        var rows = picks.Select(p => new WeekendRow(
            p.Site.DiveIndex,
            p.Site.Name,
            Place(p.Site),
            string.Format(culture, texts.WeekendDetails, Temperature(p.Site), Thermocline(p.Site) ?? texts.ThermoclineUndetermined),
            Weekday(p.Date, culture))).ToList();
        var image = new WeekendImage(string.Format(culture, texts.WeekendLabel, daysText), texts.WeekendTitle, rows, texts.Disclaimer);
        var lines = picks.Select(p => string.Format(culture, texts.CaptionLine, Weekday(p.Date, culture), p.Site.Name, p.Site.WaterBodyName, p.Site.DiveIndex.ToString("0.0", CultureInfo.InvariantCulture)));
        var caption = string.Format(culture, texts.Caption, string.Join("\n", lines));
        return new RenderedPost(renderer.Weekend(image), caption, [.. picks.Select(p => p.Site.Slug)]);
    }

    /// <summary>Das Titelbild, wenn es öffentlich ist und in den Kanälen erscheinen darf (`cms.md`, «Medien»).</summary>
    private async Task<HeroPhoto?> LoadHeroPhoto(string slug, CancellationToken ct)
    {
        var hero = await dbContext.DiveSites.AsNoTracking()
            .Where(d => d.Slug == slug && d.HeroMediaId != null)
            .Join(dbContext.MediaItems.Where(m => m.IsPublic && m.ChannelsAllowed && m.Kind == MediaKind.Photo), d => d.HeroMediaId, m => m.Id, (d, m) => new { m.Id, m.Width, m.Photographer })
            .FirstOrDefaultAsync(ct);
        if (hero is null)
        {
            return null;
        }

        var width = MediaFiles.WidthsFor(hero.Width).LastOrDefault(w => w <= PhotoWidth, MediaFiles.WidthsFor(hero.Width)[0]);
        var content = await media.LoadPublic(hero.Id, MediaFiles.Rendition(width), ct);
        return content is null ? null : new HeroPhoto(content, hero.Photographer);
    }

    private static ImageThermocline CrossSection(RankedSite site, SocialTexts texts, CultureInfo culture) =>
        Thermocline(site) is { } range
            ? new ImageThermocline(site.ThermoclineTop, site.ThermoclineBottom, string.Format(culture, texts.Thermocline, Metres(site.ThermoclineTop!.Value), Metres(site.ThermoclineBottom!.Value)), texts.BelowClearer)
            : new ImageThermocline(null, null, site.ThermoclineUndetermined ? texts.ThermoclineUndetermined : texts.Mixed, null);

    private static string? Thermocline(RankedSite site) =>
        site.ThermoclineTop is { } top && site.ThermoclineBottom is { } bottom ? $"{Metres(top)}–{Metres(bottom)} m" : null;

    private static string Temperature(RankedSite site) =>
        site.SurfaceTemperature is { } t ? $"{t.ToString("0.0", CultureInfo.InvariantCulture)} °C" : "–";

    private static string Metres(decimal value) => Math.Round(value).ToString("0", CultureInfo.InvariantCulture);

    private static string Place(RankedSite site) => site.Municipality is { Length: > 0 } m ? $"{m} · {site.WaterBodyName}" : site.WaterBodyName;

    private static string Weekday(DateOnly date, CultureInfo culture) => culture.DateTimeFormat.GetAbbreviatedDayName(date.DayOfWeek).TrimEnd('.');

    private record RenderedPost(byte[] Jpeg, string? Caption, IReadOnlyList<string> Slugs);

    private record HeroPhoto(byte[] Content, string Photographer);
}
