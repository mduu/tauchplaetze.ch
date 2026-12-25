using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Tauchplaetze.Core.CrossCutting.Time;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Data;
using Tauchplaetze.Core.Data.Entities;
using Tauchplaetze.Core.Features.DiveSites;
using Tauchplaetze.Core.Features.Echolot;
using Tauchplaetze.Core.Features.FillingStations;
using Tauchplaetze.Core.Features.Forecasts;
using Tauchplaetze.Core.Features.Forecasts.Queries;
using Tauchplaetze.Core.Features.Media;
using Tauchplaetze.Core.Features.Susv;
using Tauchplaetze.Core.Features.WaterBodies;

namespace Tauchplaetze.Core.Features.Social.Commands;

/// <summary>
/// Postet tagsüber die Story «Bester Platz heute» und am Freitag den Ausblick aufs Wochenende (Story 009),
/// am Abend den nächsten Eintrag aus dem Echolot (Story 010) und zu jeder Zeit neu bestätigte Einträge des SUSV (Story 013).
/// Pro Tag und Art höchstens ein Post, beim SUSV einer pro Eintrag: Ein späterer Termin holt nur nach, was vor dem Veröffentlichen scheiterte.
/// </summary>
/// <param name="OnlySusv">Nur die Einträge des SUSV, etwa gleich nach einer Bestätigung.</param>
public record PublishInstagramCommand(SocialTexts Texts, bool OnlySusv = false);

/// <summary>Die Texte aus den Ressourcen (Keys <c>Social_*</c> in `ForecastStrings`) in der Sprache des Kontos, mit den Platzhaltern der <c>.resx</c>.</summary>
public record SocialTexts
{
    public required string Culture { get; init; }

    public required string StoryLabel { get; init; }

    public required string WeekendLabel { get; init; }

    public required string WeekendDays { get; init; }

    public required string WeekendTitle { get; init; }

    public required string WaterLabel { get; init; }

    public required string VisibilityLabel { get; init; }

    public required string ThermoclineLabel { get; init; }

    public required string WindLabel { get; init; }

    public required string WindValue { get; init; }

    public required string VisibilityValue { get; init; }

    public required string ThermoclineValue { get; init; }

    public required string Thermocline { get; init; }

    public required string ThermoclineUndetermined { get; init; }

    public required string Mixed { get; init; }

    public required string BelowClearer { get; init; }

    public required string Photo { get; init; }

    public required string AllSites { get; init; }

    public required string Disclaimer { get; init; }

    public required string Sources { get; init; }

    public required string Caption { get; init; }

    public required string CaptionLine { get; init; }

    public required string FeatureLabel { get; init; }

    public required string FeatureFooter { get; init; }

    public required string FeatureCaption { get; init; }

    public required string NewSiteBadge { get; init; }

    public required string NewSiteLabel { get; init; }

    public required string NewSiteFooter { get; init; }

    public required string NewSiteCaption { get; init; }

    public required string ChipDepth { get; init; }

    public required string ChipEntryPoints { get; init; }

    public required string ChipSketch { get; init; }

    public required string ChipApproach { get; init; }

    public required string StationNewBadge { get; init; }

    public required string StationDescribedBadge { get; init; }

    public required string StationFooter { get; init; }

    public required string StationNewCaption { get; init; }

    public required string StationDescribedCaption { get; init; }

    public required string StationGases { get; init; }

    public required string ChipOutdoor { get; init; }

    public required string ChipAccess { get; init; }

    public required string ChipMembers { get; init; }

    public required string ChipHours { get; init; }

    public required string ChipPrices { get; init; }

    public required string ChipRequirements { get; init; }

    public required string ChipInstructions { get; init; }

    public required IReadOnlyDictionary<FillingGas, string> Gases { get; init; }

    public required IReadOnlyDictionary<FillingStationOperator, string> StationOperators { get; init; }

    public required string SusvLabel { get; init; }

    public required string SusvSite { get; init; }

    public required string SusvSites { get; init; }

    public required string SusvMoreSites { get; init; }

    public required string SusvSource { get; init; }

    public required string SusvCaption { get; init; }

    public required string SusvFrom { get; init; }

    public required string SusvUntil { get; init; }

    public required string SusvPeriod { get; init; }

    public required string SusvYearly { get; init; }

    /// <summary>Plakette einer Einschränkung nach Art, etwa «Gesperrt».</summary>
    public required IReadOnlyDictionary<NoticeKind, string> SusvKinds { get; init; }

    /// <summary>Plakette eines Projekts nach Thema, etwa «Defibrillator (AED)».</summary>
    public required IReadOnlyDictionary<SusvTopic, string> SusvTopicBadges { get; init; }

    /// <summary>Fester Satz eines Projekts wie auf der Platzseite (Story 004), etwa «Defibrillator (AED) am Platz».</summary>
    public required IReadOnlyDictionary<SusvTopic, string> SusvTopicTexts { get; init; }

    /// <summary>Meterbereich je Stufe, etwa «6–10 m». Ohne Eintrag (unbekannt) fehlt die Sicht.</summary>
    public required IReadOnlyDictionary<VisibilityIndicator, string> Visibility { get; init; }

    /// <summary>Kurze Gründe nach Code, etwa «ruhig».</summary>
    public required IReadOnlyDictionary<ReasonCode, string> ShortReasons { get; init; }
}

/// <param name="Error">Der erste Fehler bei Instagram. Die übrigen Posts versucht der Lauf trotzdem.</param>
public record PublishInstagramResult(int Posted, int Skipped, string? Error = null);

internal class PublishInstagramHandler(
    IQueryHandler<GetBestSitesQuery, BestSites> bestSites,
    TauchplaetzeDbContext dbContext,
    IEcholotNews news,
    IMediaStore media,
    SocialImageRenderer renderer,
    ISocialImageStore images,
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
        var due = command.OnlySusv ? [] : await Due(today, ct);
        var susv = await SusvDue(today, ct);
        if (due.Count == 0 && susv.Count == 0)
        {
            return new PublishInstagramResult(0, 0);
        }

        var token = options.Value.AccessToken!;
        var (posted, skipped) = (0, 0);
        string? error = null;
        void Count(SendResult result)
        {
            posted += result.Posted ? 1 : 0;
            skipped += !result.Posted && result.Error is null ? 1 : 0;
            error ??= result.Error;
        }

        foreach (var kind in due)
        {
            var post = kind switch
            {
                SocialPostKind.Story => await Story(command.Texts, today, ct),
                SocialPostKind.Weekend => await Weekend(command.Texts, today, ct),
                SocialPostKind.Echolot => await Echolot(command.Texts, today, ct),
                _ => throw new ArgumentOutOfRangeException(nameof(command), kind, "Unknown post kind"),
            };
            Count(post is null ? SendResult.Skipped : await Send(post, kind, today, token, ct));
        }

        foreach (var entryId in susv)
        {
            Count(await Send(await Susv(command.Texts, entryId, ct), SocialPostKind.Susv, today, token, ct));
        }

        await DeleteOldImages(ct);
        return new PublishInstagramResult(posted, skipped, error);
    }

    private async Task DeleteOldImages(CancellationToken ct)
    {
        try
        {
            await images.DeleteOlderThan(time.GetUtcNow(), ct);
        }
        catch (Exception ex) when (InstagramClient.IsFailure(ex, ct))
        {
            logger.LogWarning(ex, "Old Instagram images not deleted, the next run retries");
        }
    }

    /// <summary>
    /// Reserviert den Post vor dem Senden, damit nie ein Post doppelt erscheint. Scheitert ein Schritt vor dem Veröffentlichen,
    /// gibt der Job die Reservierung frei, und der nächste Termin versucht es erneut. Scheitert das Veröffentlichen selbst, bleibt sie stehen.
    /// </summary>
    /// <remarks>Hat ein gleichzeitiger Lauf den Post schon reserviert (Unique Index), lässt dieser Lauf ihn aus.</remarks>
    private async Task<SendResult> Send(RenderedPost post, SocialPostKind kind, DateOnly today, string token, CancellationToken ct)
    {
        var reservation = new SocialPost
        {
            Date = today, Kind = kind, Subject = post.Subject, DiveSiteSlugs = string.Join(',', post.Slugs), MediaId = post.MediaId, PostedAt = time.GetUtcNow(),
        };
        dbContext.SocialPosts.Add(reservation);
        try
        {
            await dbContext.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (!ct.IsCancellationRequested)
        {
            dbContext.Entry(reservation).State = EntityState.Detached;
            logger.LogInformation(ex, "Instagram {Kind} {Subject} already reserved by another run", kind, post.Subject);
            return SendResult.Skipped;
        }

        PreparedPost prepared;
        try
        {
            var url = await images.Save(today, kind, post.Subject, post.Jpeg, ct);
            prepared = await instagram.Prepare(token, url, kind, post.Caption, ct);
        }
        catch (Exception ex)
        {
            dbContext.SocialPosts.Remove(reservation);
            await dbContext.SaveChangesAsync(CancellationToken.None);
            if (!InstagramClient.IsFailure(ex, ct))
            {
                throw;
            }

            logger.LogWarning(ex, "Instagram {Kind} not prepared, the next run time today retries", kind);
            return new SendResult(false, ex.Message);
        }

        try
        {
            reservation.ExternalId = await instagram.Publish(token, prepared, ct);
            await dbContext.SaveChangesAsync(ct);
            logger.LogInformation("Instagram {Kind} posted for {Sites}", kind, reservation.DiveSiteSlugs);
            return SendResult.Done;
        }
        catch (Exception ex) when (InstagramClient.IsFailure(ex, ct))
        {
            logger.LogError(ex, "Instagram {Kind} publish failed, the post may exist. No retry, to avoid a double post", kind);
            return new SendResult(false, ex.Message);
        }
    }

    private async Task<List<SocialPostKind>> Due(DateOnly today, CancellationToken ct)
    {
        var done = await dbContext.SocialPosts.AsNoTracking().Where(p => p.Date == today).Select(p => p.Kind).ToListAsync(ct);
        SocialPostKind[] kinds = SocialRules.IsEvening(time.GetUtcNow()) ? [SocialPostKind.Echolot]
            : SocialRules.IsWeekendPostDay(today) ? [SocialPostKind.Story, SocialPostKind.Weekend]
            : [SocialPostKind.Story];
        return [.. kinds.Except(done)];
    }

    /// <summary>Neu bestätigte Einträge des SUSV ohne Post, die älteste Bestätigung zuerst, höchstens <see cref="SocialRules.SusvPerRun"/>.</summary>
    private async Task<List<Guid>> SusvDue(DateOnly today, CancellationToken ct)
    {
        var from = SwissTime.ToUtc(SocialRules.SusvStart, 0);
        var posted = (await dbContext.SocialPosts.AsNoTracking().Where(p => p.Kind == SocialPostKind.Susv).Select(p => p.Subject!).ToListAsync(ct)).ToHashSet();
        var confirmed = await dbContext.SusvEntries.AsNoTracking()
            .Where(e => e.ReviewStatus == SusvReviewStatus.Confirmed && e.RemovedAt == null && e.FirstConfirmedAt >= from)
            .Where(e => e.Topic != SusvTopic.Restriction || e.NoticeKind != null)
            .Where(e => e.Sites.Any(s => dbContext.DiveSites.Any(d => d.Id == s.DiveSiteId && d.Status == DiveSiteStatus.Published)))
            .OrderBy(e => e.FirstConfirmedAt)
            .Select(e => new { e.Id, e.Topic, e.ValidFrom, e.ValidUntil, e.RecursYearly, FirstConfirmedAt = e.FirstConfirmedAt!.Value })
            .ToListAsync(ct);
        return [.. confirmed
            .Where(e => !posted.Contains(SocialRules.SusvSubject(e.Id)))
            .Where(e => SocialRules.SusvDue(e.Topic, new NoticePeriod(e.ValidFrom, e.ValidUntil, e.RecursYearly), e.FirstConfirmedAt, today))
            .Take(SocialRules.SusvPerRun)
            .Select(e => e.Id)];
    }

    private async Task<RenderedPost> Susv(SocialTexts texts, Guid entryId, CancellationToken ct)
    {
        var entry = await dbContext.SusvEntries.AsNoTracking()
            .Where(e => e.Id == entryId)
            .Select(e => new
            {
                e.Topic, e.NoticeKind, e.ValidFrom, e.ValidUntil, e.RecursYearly, FirstConfirmedAt = e.FirstConfirmedAt!.Value,
                Texts = e.Translations.Where(t => t.Culture == texts.Culture || t.Culture == "de").Select(t => new { t.Culture, t.Title, t.Text, t.Teaser }).ToList(),
                SiteIds = e.Sites.Select(s => s.DiveSiteId).ToList(),
            })
            .SingleAsync(ct);
        var sites = await dbContext.DiveSites.AsNoTracking()
            .Where(d => entry.SiteIds.Contains(d.Id) && d.Status == DiveSiteStatus.Published)
            .OrderBy(d => d.Name)
            .Select(d => new { d.Slug, d.Name, d.WaterBody!.NameDe, d.WaterBody.NameEn, d.WaterBody.NameFr, d.WaterBody.NameIt })
            .ToListAsync(ct);

        var culture = CultureInfo.GetCultureInfo(texts.Culture);
        var names = sites.Select(d => $"{d.Name} ({WaterBodyNames.In(texts.Culture, d.NameDe, d.NameEn, d.NameFr, d.NameIt)})").ToList();
        var shown = string.Join(" · ", names.Take(SocialRules.SusvSitesShown));
        if (names.Count > SocialRules.SusvSitesShown)
        {
            shown += " " + string.Format(culture, texts.SusvMoreSites, names.Count - SocialRules.SusvSitesShown);
        }

        var text = entry.Texts.FirstOrDefault(t => t.Culture == texts.Culture) ?? entry.Texts.First(t => t.Culture == "de");
        var restriction = entry.Topic == SusvTopic.Restriction;
        var body = restriction ? SusvRules.OneLine(text.Text ?? text.Teaser ?? "") : "";
        var title = restriction ? SusvRules.OneLine(text.Title) : texts.SusvTopicTexts[entry.Topic];
        var period = restriction ? Period(texts, new NoticePeriod(entry.ValidFrom, entry.ValidUntil, entry.RecursYearly), culture) : null;
        var sitesLabel = sites.Count == 1 ? texts.SusvSite : texts.SusvSites;
        var image = new SusvImage(
            restriction ? texts.SusvKinds[entry.NoticeKind!.Value] : texts.SusvTopicBadges[entry.Topic],
            entry.NoticeKind is NoticeKind.Closure or NoticeKind.Warning,
            string.Format(culture, texts.SusvLabel, $"{SwissTime.DayOf(entry.FirstConfirmedAt):dd.MM.}"),
            title,
            period,
            body.Length == 0 ? null : SusvRules.Shorten(body, SocialRules.SusvImageTextLength),
            sitesLabel,
            shown,
            texts.SusvSource,
            texts.NewSiteFooter);
        var heading = period is null ? title : $"{title} ({period})";
        var caption = string.Format(culture, texts.SusvCaption, heading, SusvRules.Shorten(body, SocialRules.SusvCaptionTextLength), sitesLabel, string.Join(", ", names))
            .Replace("\n\n\n\n", "\n\n", StringComparison.Ordinal);
        return new RenderedPost(renderer.Susv(image), caption, [.. sites.Select(d => d.Slug)], null, SocialRules.SusvSubject(entryId));
    }

    /// <summary>Zeitraum einer Einschränkung wie auf der Platzseite, <c>null</c> ohne Datum.</summary>
    private static string? Period(SocialTexts texts, NoticePeriod period, CultureInfo culture) => period switch
    {
        { Yearly: true, From: { } from, Until: { } until } => string.Format(culture, texts.SusvYearly, $"{from:dd.MM.}", $"{until:dd.MM.}"),
        { From: { } from, Until: { } until } => string.Format(culture, texts.SusvPeriod, $"{from:dd.MM.yyyy}", $"{until:dd.MM.yyyy}"),
        { From: { } from } => string.Format(culture, texts.SusvFrom, $"{from:dd.MM.yyyy}"),
        { Until: { } until } => string.Format(culture, texts.SusvUntil, $"{until:dd.MM.yyyy}"),
        _ => null,
    };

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
        var visibility = await Visibility(texts, site.Slug, today, ct);
        var values = new List<ImageValue>();
        if (site.SurfaceTemperature is { } surface)
        {
            values.Add(new ImageValue(texts.WaterLabel, $"{Number(surface)} °C"));
        }

        if (visibility is not null)
        {
            values.Add(new ImageValue(texts.VisibilityLabel, visibility));
        }

        if (site.HasDepthProfile && Thermocline(site) is { } thermocline)
        {
            values.Add(new ImageValue(texts.ThermoclineLabel, thermocline, Signal: true));
        }

        if (visibility is null && site.WindBeaufort is { } wind)
        {
            values.Add(new ImageValue(texts.WindLabel, string.Format(culture, texts.WindValue, wind)));
        }

        var image = new StoryImage(
            string.Format(culture, texts.StoryLabel, $"{Weekday(today, culture)} {today:dd.MM.}"),
            site.Name,
            Place(site),
            site.DiveIndex,
            photo?.Content,
            photo is null ? null : string.Format(culture, texts.Photo, photo.Photographer),
            values,
            site.HasDepthProfile ? CrossSection(site, texts, culture) : null,
            string.Join(" · ", site.Reasons.Select(r => texts.ShortReasons.GetValueOrDefault(r)).OfType<string>().Distinct()),
            texts.Sources,
            texts.AllSites);
        return new RenderedPost(renderer.Story(image), null, [site.Slug], photo?.Id, null);
    }

    private async Task<RenderedPost?> Weekend(SocialTexts texts, DateOnly today, CancellationToken ct)
    {
        var saturday = today.AddDays(1);
        var sunday = saturday.AddDays(1);
        var days = new List<BestSites>();
        foreach (var date in new[] { saturday, sunday })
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
        var rows = new List<WeekendRow>();
        foreach (var pick in picks)
        {
            var visibility = await Visibility(texts, pick.Site.Slug, pick.Date, ct);
            var details = new[]
            {
                visibility is null ? null : string.Format(culture, texts.VisibilityValue, visibility),
                !pick.Site.HasDepthProfile ? null
                    : Thermocline(pick.Site) is { } range ? string.Format(culture, texts.ThermoclineValue, range)
                    : NoThermocline(pick.Site, texts),
            };
            rows.Add(new WeekendRow(pick.Site.DiveIndex, pick.Site.Name, Place(pick.Site), string.Join(" · ", details.OfType<string>()), Weekday(pick.Date, culture)));
        }

        var daysText = string.Format(culture, texts.WeekendDays, $"{Weekday(saturday, culture)} {saturday:dd.}", $"{Weekday(sunday, culture)} {sunday:dd.MM.}");
        var image = new WeekendImage(string.Format(culture, texts.WeekendLabel, daysText), texts.WeekendTitle, rows, texts.Disclaimer, texts.Sources);
        var lines = picks.Select(p => string.Format(culture, texts.CaptionLine, Weekday(p.Date, culture), p.Site.Name, p.Site.WaterBodyName, Number(p.Site.DiveIndex)));
        var caption = string.Format(culture, texts.Caption, string.Join("\n", lines), texts.Sources);
        return new RenderedPost(renderer.Weekend(image), caption, [.. picks.Select(p => p.Site.Slug)], null, null);
    }

    private async Task<RenderedPost?> Echolot(SocialTexts texts, DateOnly today, CancellationToken ct)
    {
        var oldest = SocialRules.EcholotOldest(today);
        var posted = await dbContext.SocialPosts.AsNoTracking().Where(p => p.Subject != null && p.Date >= oldest).Select(p => p.Subject!).ToListAsync(ct);
        var from = SwissTime.ToUtc(oldest < SocialRules.EcholotStart ? SocialRules.EcholotStart : oldest, 0);
        var sites = await dbContext.DiveSites.AsNoTracking()
            .Where(s => s.Status == DiveSiteStatus.Published && s.FirstDescribedAt >= from)
            .Select(s => new DescribedSiteRef(s.Id, s.FirstDescribedAt!.Value))
            .ToListAsync(ct);
        var next = SocialRules.EcholotNext(news.All, sites, await FillingStationNews.Read(dbContext, ct), posted.ToHashSet(), today);
        if (next is null)
        {
            logger.LogInformation("Nothing new in the Echolot, no Instagram post");
            return null;
        }

        return next switch
        {
            { News: { } item } => await Feature(texts, item, next.Subject, ct),
            { Station: { } station } => await Station(texts, station, next.Subject, ct),
            _ => await NewSite(texts, next.SiteId!.Value, next.Subject, ct),
        };
    }

    private async Task<RenderedPost> Feature(SocialTexts texts, NewsItem item, string subject, CancellationToken ct)
    {
        var culture = CultureInfo.GetCultureInfo(texts.Culture);
        var text = item.In(texts.Culture);
        var screenshot = item.Screenshot is null ? null : await LoadScreenshot(item.Id!, ct);
        var image = new FeatureImage(string.Format(culture, texts.FeatureLabel, $"{item.Date:dd.MM.}"), text.Title, text.Text, screenshot, texts.FeatureFooter);
        var caption = string.Format(culture, texts.FeatureCaption, text.Title, text.Text);
        return new RenderedPost(renderer.Feature(image), caption, [], null, subject);
    }

    private async Task<RenderedPost> NewSite(SocialTexts texts, Guid id, string subject, CancellationToken ct)
    {
        var site = await dbContext.DiveSites.AsNoTracking()
            .Where(s => s.Id == id)
            .Select(s => new
            {
                s.Slug, s.Name, s.Municipality, s.MaxDepth, s.FirstDescribedAt, HasSketch = s.Sketch != null, EntryPoints = s.EntryPoints.Count,
                s.WaterBody!.NameDe, s.WaterBody.NameEn, s.WaterBody.NameFr, s.WaterBody.NameIt,
                Text = s.Translations.Where(t => t.Culture == texts.Culture).Select(t => new { t.UnderwaterDescription, t.ApproachInfo }).FirstOrDefault(),
            })
            .SingleAsync(ct);
        var culture = CultureInfo.GetCultureInfo(texts.Culture);
        var water = WaterBodyNames.In(texts.Culture, site.NameDe, site.NameEn, site.NameFr, site.NameIt);
        var place = site.Municipality is { Length: > 0 } m ? $"{m} · {water}" : water;
        var chips = new[]
        {
            site.MaxDepth is { } depth ? string.Format(culture, texts.ChipDepth, depth) : null,
            site.EntryPoints > 0 ? texts.ChipEntryPoints : null,
            site.HasSketch ? texts.ChipSketch : null,
            string.IsNullOrWhiteSpace(site.Text?.ApproachInfo) ? null : texts.ChipApproach,
        };
        var photo = await LoadHeroPhoto(site.Slug, ct);
        var teaser = SocialRules.Teaser(site.Text?.UnderwaterDescription);
        var described = SwissTime.DayOf(site.FirstDescribedAt!.Value);
        var image = new NewSiteImage(
            texts.NewSiteBadge,
            string.Format(culture, texts.NewSiteLabel, $"{described:dd.MM.}"),
            site.Name,
            place,
            photo?.Content,
            photo is null ? null : string.Format(culture, texts.Photo, photo.Photographer),
            teaser,
            [.. chips.OfType<string>()],
            texts.NewSiteFooter);
        var caption = string.Format(culture, texts.NewSiteCaption, site.Name, place.Replace(" · ", ", ", StringComparison.Ordinal), teaser ?? "").Replace("\n\n\n\n", "\n\n", StringComparison.Ordinal);
        return new RenderedPost(renderer.NewSite(image), caption, [site.Slug], photo?.Id, subject);
    }

    private async Task<RenderedPost> Station(SocialTexts texts, StationNews item, string subject, CancellationToken ct)
    {
        var station = await dbContext.FillingStations.AsNoTracking()
            .Include(s => s.Gases)
            .Include(s => s.Translations)
            .AsSplitQuery()
            .SingleAsync(s => s.Id == item.Id, ct);
        var culture = CultureInfo.GetCultureInfo(texts.Culture);
        var offered = station.Gases.Select(g => g.Gas).ToList();
        var gases = offered.Count == 0 ? [] : texts.Gases.Where(g => FillingStationRules.Fills(offered, g.Key)).OrderBy(g => g.Key).Select(g => g.Value).ToList();
        var gasLine = gases.Count == 0 ? null : string.Format(culture, texts.StationGases, string.Join(", ", gases));
        var place = string.Join(" · ", new[] { station.Locality, texts.StationOperators[station.Operator] }.Where(p => !string.IsNullOrEmpty(p)));
        var photo = await LoadPhoto(station.HeroMediaId, ct);
        var image = new NewSiteImage(
            item.IsNew ? texts.StationNewBadge : texts.StationDescribedBadge,
            string.Format(culture, texts.NewSiteLabel, $"{SwissTime.DayOf(item.At):dd.MM.}"),
            station.Name,
            place,
            photo?.Content,
            photo is null ? null : string.Format(culture, texts.Photo, photo.Photographer),
            gasLine,
            StationChips(texts, station),
            texts.StationFooter,
            SusvLogo: FillingStationRules.AttributionOf(station) != SusvAttribution.None);
        var caption = string.Format(culture, item.IsNew ? texts.StationNewCaption : texts.StationDescribedCaption, station.Name, place.Replace(" · ", ", ", StringComparison.Ordinal), gasLine ?? "")
            .Replace("\n\n\n\n", "\n\n", StringComparison.Ordinal);
        return new RenderedPost(renderer.NewSite(image), caption, [], photo?.Id, subject);
    }

    private static IReadOnlyList<string> StationChips(SocialTexts texts, FillingStation station)
    {
        bool Has(Func<FillingStationTranslation, string?> text) => station.Translations.Any(t => !string.IsNullOrWhiteSpace(text(t)));
        var chips = new (bool Shown, string Text)[]
        {
            (station.HasOutdoorFilling, texts.ChipOutdoor),
            (station.Access == FillingStationAccess.MembersOnly, texts.ChipMembers),
            (station.FillingPlan is not null || Has(t => t.FillingHours), texts.ChipHours),
            (station.Gases.Any(g => new[] { g.Price, g.PriceEn, g.PriceFr, g.PriceIt }.Any(price => !string.IsNullOrWhiteSpace(price))), texts.ChipPrices),
            (Has(t => t.AccessDetails), texts.ChipAccess),
            (Has(t => t.Requirements), texts.ChipRequirements),
            (Has(t => t.Instructions), texts.ChipInstructions),
            (Has(t => t.Directions), texts.ChipApproach),
        };
        return [.. chips.Where(c => c.Shown).Select(c => c.Text)];
    }

    private async Task<byte[]?> LoadScreenshot(string newsId, CancellationToken ct)
    {
        try
        {
            return await images.LoadScreenshot(newsId, ct);
        }
        catch (Exception ex) when (InstagramClient.IsFailure(ex, ct))
        {
            logger.LogWarning(ex, "Screenshot for news {NewsId} not loaded, the post shows no screenshot", newsId);
            return null;
        }
    }

    private async Task<HeroPhoto?> LoadHeroPhoto(string slug, CancellationToken ct) =>
        await LoadPhoto(await dbContext.DiveSites.AsNoTracking().Where(d => d.Slug == slug).Select(d => d.HeroMediaId).FirstOrDefaultAsync(ct), ct);

    /// <summary>Das Titelbild, wenn es öffentlich ist und in den Kanälen erscheinen darf (`cms.md`, «Medien»).</summary>
    private async Task<HeroPhoto?> LoadPhoto(Guid? heroId, CancellationToken ct)
    {
        var hero = heroId is null ? null : await dbContext.MediaItems.AsNoTracking()
            .Where(m => m.Id == heroId && m.IsPublic && m.ChannelsAllowed && m.Kind == MediaKind.Photo)
            .Select(m => new { m.Id, m.Width, m.Photographer })
            .FirstOrDefaultAsync(ct);
        if (hero is null)
        {
            return null;
        }

        var widths = MediaFiles.WidthsFor(hero.Width);
        var width = widths.LastOrDefault(w => w <= PhotoWidth, widths[0]);
        try
        {
            var content = await media.LoadPublic(hero.Id, MediaFiles.Rendition(width), ct);
            return content is null ? null : new HeroPhoto(hero.Id, content, hero.Photographer);
        }
        catch (Exception ex) when (InstagramClient.IsFailure(ex, ct))
        {
            logger.LogWarning(ex, "Hero photo {MediaId} not loaded, the post shows no photo", hero.Id);
            return null;
        }
    }

    /// <summary>Die Stufe des Sicht-Indikators als Meterbereich, <c>null</c> wenn sie unbekannt ist.</summary>
    private async Task<string?> Visibility(SocialTexts texts, string slug, DateOnly date, CancellationToken ct)
    {
        var indicator = await dbContext.DailyForecasts.AsNoTracking()
            .Where(f => f.Date == date && dbContext.DiveSites.Any(d => d.Id == f.DiveSiteId && d.Slug == slug))
            .Select(f => (VisibilityIndicator?)f.VisibilityIndicator)
            .FirstOrDefaultAsync(ct);
        return indicator is { } level ? texts.Visibility.GetValueOrDefault(level) : null;
    }

    private static ImageThermocline CrossSection(RankedSite site, SocialTexts texts, CultureInfo culture) =>
        site is { ThermoclineTop: { } top, ThermoclineBottom: { } bottom }
            ? new ImageThermocline(true, string.Format(culture, texts.Thermocline, Metres(top), Metres(bottom)), texts.BelowClearer)
            : new ImageThermocline(false, NoThermocline(site, texts), null);

    /// <summary>Ohne Band: nicht bestimmt (Daten fehlen) oder durchmischt (keine Schichtung), kurz wie im Ausblick.</summary>
    private static string NoThermocline(RankedSite site, SocialTexts texts) =>
        site.ThermoclineUndetermined ? texts.ThermoclineUndetermined : texts.ShortReasons.GetValueOrDefault(ReasonCode.MixedLake, texts.Mixed);

    private static string? Thermocline(RankedSite site) =>
        site is { ThermoclineTop: { } top, ThermoclineBottom: { } bottom } ? $"{Metres(top)}–{Metres(bottom)} m" : null;

    private static string Number(decimal value) => value.ToString("0.0", CultureInfo.InvariantCulture);

    private static string Metres(decimal value) => Math.Round(value).ToString("0", CultureInfo.InvariantCulture);

    private static string Place(RankedSite site) => site.Municipality is { Length: > 0 } m ? $"{m} · {site.WaterBodyName}" : site.WaterBodyName;

    private static string Weekday(DateOnly date, CultureInfo culture) => culture.DateTimeFormat.GetAbbreviatedDayName(date.DayOfWeek).TrimEnd('.');

    private record SendResult(bool Posted, string? Error)
    {
        public static readonly SendResult Done = new(true, null);

        public static readonly SendResult Skipped = new(false, null);
    }

    private record RenderedPost(byte[] Jpeg, string? Caption, IReadOnlyList<string> Slugs, Guid? MediaId, string? Subject);

    private record HeroPhoto(Guid Id, byte[] Content, string Photographer);
}
