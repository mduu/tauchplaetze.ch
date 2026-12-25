using Microsoft.EntityFrameworkCore;
using Tauchplaetze.Core.CrossCutting.Geo;
using Tauchplaetze.Core.Data;
using Tauchplaetze.Core.Data.Entities;
using Tauchplaetze.Core.Features.DiveSites;
using Tauchplaetze.Core.Features.Echolot;
using Tauchplaetze.Core.Features.FillingStations;
using Tauchplaetze.Core.Features.Forecasts;
using Tauchplaetze.Core.Features.Media;
using Tauchplaetze.Core.Features.Social;
using Tauchplaetze.Core.Features.Social.Commands;
using Tauchplaetze.Core.Features.Susv;
using Tauchplaetze.Core.Features.WaterBodies;
using Tauchplaetze.Core.Tests.Features.Media;
using Tauchplaetze.Core.Tests.Sql;

namespace Tauchplaetze.Core.Tests.Features.Social;

public class PublishInstagramTests(SqlServer sql) : SqlTest(sql)
{
    private const string Instagram = "graph.facebook.com";

    private const string Answer = """{"id":"17890","status_code":"FINISHED"}""";

    private static readonly SocialTexts Texts = new()
    {
        Culture = "de", StoryLabel = "Bester Platz heute · {0}", WeekendLabel = "Ausblick · {0}", WeekendDays = "{0} und {1}", WeekendTitle = "Wo tauchen wir?",
        WaterLabel = "Wasser", VisibilityLabel = "Sicht", ThermoclineLabel = "Sprungschicht", WindLabel = "Wind", WindValue = "{0} Bft",
        VisibilityValue = "Sicht {0}", ThermoclineValue = "Sprungschicht {0}", Thermocline = "{0}–{1} m Sprungschicht", ThermoclineUndetermined = "nicht bestimmt",
        Mixed = "durchmischt", BelowClearer = "darunter oft klarer", Photo = "Foto: {0}", AllSites = "Alle Plätze", Disclaimer = "Ohne Gewähr",
        Sources = "Daten: Eawag Alplakes", Caption = "{0}\n{1}", CaptionLine = "{0}: {1}, {2} – {3}",
        FeatureLabel = "Echolot · {0}", FeatureFooter = "Ausprobieren", FeatureCaption = "Neu: {0}\n{1}", NewSiteBadge = "Neuer Platz", NewSiteLabel = "Echolot · {0}",
        NewSiteFooter = "Zum Platz", NewSiteCaption = "Neu beschrieben: {0}, {1}\n{2}", ChipDepth = "bis {0} m", ChipEntryPoints = "Einstieg", ChipSketch = "Skizze",
        StationNewBadge = "Neue Füllstation", StationDescribedBadge = "Neu beschrieben", StationFooter = "Zur Füllstation", StationNewCaption = "Neue Füllstation: {0}, {1}\n{2}",
        StationDescribedCaption = "Füllstation neu beschrieben: {0}, {1}\n{2}", StationGases = "Gase: {0}", ChipOutdoor = "Aussenfüllanlage", ChipAccess = "Zugang", ChipMembers = "Nur für Mitglieder",
        ChipHours = "Öffnungszeiten", ChipPrices = "Preise", ChipRequirements = "Voraussetzungen", ChipInstructions = "Anleitung",
        Gases = new Dictionary<FillingGas, string> { [FillingGas.Air] = "Luft", [FillingGas.Nitrox] = "Nitrox" },
        StationOperators = new Dictionary<FillingStationOperator, string> { [FillingStationOperator.Shop] = "Shop" },
        ChipApproach = "Anfahrt", SusvLabel = "Meldung des SUSV · {0}", SusvSite = "Platz", SusvSites = "Plätze", SusvMoreSites = "und {0} weitere",
        SusvSource = "Quelle: SUSV", SusvCaption = "Meldung des SUSV: {0}\n{1}\n{2}: {3}\nQuelle: SUSV, susv.ch", SusvFrom = "ab {0}", SusvUntil = "bis {0}",
        SusvPeriod = "{0} bis {1}", SusvYearly = "jedes Jahr {0}–{1}",
        SusvKinds = new Dictionary<NoticeKind, string> { [NoticeKind.Info] = "Hinweis", [NoticeKind.Warning] = "Warnung", [NoticeKind.Closure] = "Gesperrt" },
        SusvTopicBadges = new Dictionary<SusvTopic, string> { [SusvTopic.Defibrillator] = "Defibrillator (AED)" },
        SusvTopicTexts = new Dictionary<SusvTopic, string> { [SusvTopic.Defibrillator] = "Defibrillator (AED) am Platz" },
        Visibility = new Dictionary<VisibilityIndicator, string> { [VisibilityIndicator.Good] = "6–10 m" },
        ShortReasons = new Dictionary<ReasonCode, string>(),
    };

    [SqlFact]
    public async Task Ein_zweiter_Lauf_am_selben_Tag_postet_die_Story_nicht_noch_einmal()
    {
        // Arrange
        await Sql.Arrange(db => Seed(db, 8.1m));
        Sql.Sources.Overrides[Instagram] = Answer;

        // Act
        var first = await Publish();
        var second = await Publish();

        // Assert
        Assert.Equal((1, 0), (first.Posted, second.Posted));
        var publish = Assert.Single(Sql.Sources.Posts, p => p.Url.EndsWith("/42/media_publish", StringComparison.Ordinal));
        Assert.Equal("creation_id=17890", publish.Body);
        Assert.Contains(Sql.Sources.Posts, p => p.Url.EndsWith("/42/media", StringComparison.Ordinal) && p.Body.Contains("media_type=STORIES", StringComparison.Ordinal));
    }

    [SqlFact]
    public async Task Unter_Index_7_postet_der_Job_nichts()
    {
        // Arrange
        await Sql.Arrange(db => Seed(db, 6.9m));
        Sql.Sources.Overrides[Instagram] = Answer;

        // Act
        var result = await Publish();

        // Assert
        Assert.Equal((0, 1), (result.Posted, result.Skipped));
        Assert.DoesNotContain(Sql.Sources.Posts, p => p.Url.Contains(Instagram, StringComparison.Ordinal));
    }

    [SqlTheory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Das_Titelbild_erscheint_auf_Instagram_nur_mit_Erlaubnis_fuer_die_Kanaele(bool channelsAllowed)
    {
        // Arrange
        var photo = Guid.CreateVersion7();
        await Sql.Arrange(db => Seed(db, 8.1m, new MediaItem
        {
            Id = photo, BlobPath = photo.ToString(), Photographer = "Anna Muster", Width = 480, Height = 320, IsPublic = true, RightsConfirmed = true,
            ChannelsAllowed = channelsAllowed,
        }));
        Sql.Media.Public[$"{photo}/{MediaFiles.Rendition(480)}"] = TestImages.Jpeg();
        Sql.Sources.Overrides[Instagram] = Answer;

        // Act
        await Publish();

        // Assert
        var shown = await Sql.Read(db => db.SocialPosts.Select(p => p.MediaId).SingleAsync());
        Assert.Equal(channelsAllowed ? photo : null, shown);
    }

    [SqlFact]
    public async Task Scheitert_das_Veroeffentlichen_versucht_der_Job_es_nie_ein_zweites_Mal()
    {
        // Arrange
        await Sql.Arrange(db => Seed(db, 8.1m));
        Sql.Sources.Overrides[Instagram] = Answer;
        Sql.Sources.Statuses["media_publish"] = System.Net.HttpStatusCode.GatewayTimeout;

        // Act
        var failed = await Publish();
        Sql.Sources.Statuses.Clear();
        var later = await Publish();

        // Assert
        Assert.NotNull(failed.Error);
        Assert.Equal((0, null), (later.Posted, later.Error));
        Assert.Single(Sql.Sources.Posts, p => p.Url.EndsWith("/media_publish", StringComparison.Ordinal));
    }

    [SqlFact]
    public async Task Scheitert_die_Vorbereitung_holt_der_naechste_Termin_den_Post_nach()
    {
        // Arrange
        await Sql.Arrange(db => Seed(db, 8.1m));
        Sql.Sources.Overrides[Instagram] = Answer;
        Sql.Sources.Statuses["fields=status_code"] = System.Net.HttpStatusCode.ServiceUnavailable;

        // Act
        var failed = await Publish();
        Sql.Sources.Statuses.Clear();
        var later = await Publish();

        // Assert
        Assert.Equal((0, 1), (failed.Posted, later.Posted));
        Assert.Single(Sql.Sources.Posts, p => p.Url.EndsWith("/media_publish", StringComparison.Ordinal));
    }

    [SqlFact]
    public async Task Am_Freitag_postet_der_Job_den_Ausblick_mit_Bildtext_auch_ohne_guten_Platz_am_Freitag()
    {
        // Arrange
        Sql.Time.Now = new DateTimeOffset(2026, 10, 16, 10, 0, 0, TimeSpan.Zero);
        await Sql.Arrange(db => Seed(db, 8.1m, day: new DateOnly(2026, 10, 18)));
        Sql.Sources.Overrides[Instagram] = Answer;

        // Act
        var result = await Publish();

        // Assert
        Assert.Equal((1, 1), (result.Posted, result.Skipped));
        var container = Assert.Single(Sql.Sources.Posts, p => p.Url.EndsWith("/42/media", StringComparison.Ordinal));
        var body = Uri.UnescapeDataString(container.Body.Replace('+', ' '));
        Assert.Contains("caption=So: Riff Williams, Zürichsee – 8.1", body, StringComparison.Ordinal);
        Assert.Contains("Daten: Eawag Alplakes", body, StringComparison.Ordinal);
        Assert.DoesNotContain("STORIES", body, StringComparison.Ordinal);
    }

    [SqlFact]
    public async Task Am_Abend_postet_der_Job_zuerst_die_neue_Funktion_dann_pro_Abend_einen_neu_beschriebenen_Platz_und_keinen_zweimal()
    {
        // Arrange: Funktion und zwei Plätze, der Platz vom 06.12. vor dem vom 07.12.
        Sql.Time.Now = new DateTimeOffset(2026, 12, 8, 18, 0, 0, TimeSpan.Zero);
        Sql.News.Items.Add(new NewsItem(new DateOnly(2026, 12, 7), new Dictionary<string, NewsText> { ["de"] = new("Gezeiten", "Neu mit Wellen.") }, Id: "wellen"));
        await Sql.Arrange(db =>
        {
            var lake = new WaterBody { Slug = "walensee", NameDe = "Walensee", WaterBodyType = WaterBodyType.Lake, Centroid = GeoPoints.Create(47.12, 9.2), IsActive = true };
            db.DiveSites.AddRange(
                Described(lake, "spaeter", new DateTimeOffset(2026, 12, 7, 9, 0, 0, TimeSpan.Zero)),
                Described(lake, "frueher", new DateTimeOffset(2026, 12, 6, 9, 0, 0, TimeSpan.Zero)),
                Described(lake, "vor-dem-start", new DateTimeOffset(2026, 12, 4, 9, 0, 0, TimeSpan.Zero)));
            return Task.CompletedTask;
        });
        Sql.Sources.Overrides[Instagram] = Answer;

        // Act: vier Abende, am ersten Abend zwei Läufe.
        var results = new List<PublishInstagramResult> { await Publish(), await Publish() };
        for (var day = 1; day <= 3; day++)
        {
            Sql.Time.Now = Sql.Time.Now.AddDays(1);
            results.Add(await Publish());
        }

        // Assert
        Assert.Equal([1, 0, 1, 1, 0], results.Select(r => r.Posted));
        var subjects = await Sql.Read(db => db.SocialPosts.OrderBy(p => p.Date).Select(p => p.Subject!).ToListAsync());
        Assert.Equal("news:wellen", subjects[0]);
        Assert.Equal(["frueher", "spaeter"], await Sql.Read(db => db.SocialPosts.Where(p => p.Subject!.StartsWith("site:")).OrderBy(p => p.Date).Select(p => p.DiveSiteSlugs).ToListAsync()));
        var first = Uri.UnescapeDataString(Sql.Sources.Posts.Single(p => p.Url.EndsWith("/42/media", StringComparison.Ordinal) && p.Body.Contains("2026-12-08", StringComparison.Ordinal)).Body.Replace('+', ' '));
        Assert.Contains("caption=Neu: Gezeiten", first, StringComparison.Ordinal);
        Assert.DoesNotContain("STORIES", first, StringComparison.Ordinal);
    }

    [SqlFact]
    public async Task Am_Abend_postet_der_Job_jede_neue_oder_erstmals_beschriebene_Fuellstation_einmal_und_den_Erstbestand_sonst_nicht()
    {
        // Arrange
        var day = new DateTimeOffset(2026, 12, 27, 9, 0, 0, TimeSpan.Zero);
        Sql.Time.Now = day.AddHours(9);
        await Sql.Arrange(db =>
        {
            db.FillingStations.AddRange(
                Station("Erstbestand", initial: true, day.AddDays(-5), describedAt: null),
                Station("Ergänzt", initial: true, day.AddDays(-5), describedAt: day),
                Station("Neu", initial: false, day.AddHours(-1), describedAt: day.AddHours(1)),
                Station("Vor dem Start", initial: false, day.AddDays(-4), describedAt: null),
                Station("Archiviert", initial: false, day, describedAt: day, FillingStationStatus.Archived));
            return Task.CompletedTask;
        });
        Sql.Sources.Overrides[Instagram] = Answer;

        // Act
        var results = new List<int>();
        for (var evening = 0; evening < 3; evening++)
        {
            results.Add((await Publish()).Posted);
            Sql.Time.Now = Sql.Time.Now.AddDays(1);
        }

        // Assert
        Assert.Equal([1, 1, 0], results);
        var captions = Sql.Sources.Posts.Where(p => p.Url.EndsWith("/42/media", StringComparison.Ordinal)).Select(p => Uri.UnescapeDataString(p.Body.Replace('+', ' '))).Order(StringComparer.Ordinal).ToList();
        Assert.Contains("caption=Neue Füllstation: Neu, Horgen, Shop", captions[0], StringComparison.Ordinal);
        Assert.Contains("caption=Füllstation neu beschrieben: Ergänzt, Horgen, Shop\nGase: Luft, Nitrox", captions[1], StringComparison.Ordinal);
    }

    [SqlFact]
    public async Task Am_Abend_postet_der_Job_keine_Story_und_am_Morgen_kein_Echolot()
    {
        // Arrange
        Sql.Time.Now = new DateTimeOffset(2026, 10, 17, 17, 0, 0, TimeSpan.Zero);
        await Sql.Arrange(db => Seed(db, 8.1m, day: new DateOnly(2026, 10, 18)));
        Sql.News.Items.Add(new NewsItem(new DateOnly(2026, 10, 18), new Dictionary<string, NewsText> { ["de"] = new("Morgen", "Erst morgen.") }, Id: "morgen"));
        Sql.News.Items.Add(new NewsItem(new DateOnly(2026, 10, 16), new Dictionary<string, NewsText> { ["de"] = new("Neu", "Text.") }, Id: "neu"));
        Sql.Sources.Overrides[Instagram] = Answer;

        // Act
        var evening = await Publish();
        Sql.Time.Now = new DateTimeOffset(2026, 10, 18, 5, 0, 0, TimeSpan.Zero);
        var morning = await Publish();

        // Assert
        Assert.Equal((1, 1), (evening.Posted, morning.Posted));
        var kinds = await Sql.Read(db => db.SocialPosts.OrderBy(p => p.Date).Select(p => new { p.Kind, p.Subject }).ToListAsync());
        Assert.Equal([(SocialPostKind.Echolot, "news:neu"), (SocialPostKind.Story, null)], kinds.Select(k => (k.Kind, k.Subject)));
    }

    [SqlFact]
    public async Task Nach_der_Bestaetigung_postet_der_Job_jeden_neuen_Eintrag_des_SUSV_einmal_auch_mehrere_am_selben_Tag()
    {
        // Arrange: Sperrung und Defibrillator am 12.12. bestätigt. Nicht: vor dem Start bestätigt, Zeitraum vorbei, ignoriert.
        Sql.Time.Now = new DateTimeOffset(2026, 12, 12, 9, 0, 0, TimeSpan.Zero);
        var today = new DateTimeOffset(2026, 12, 12, 8, 0, 0, TimeSpan.Zero);
        await Sql.Arrange(db =>
        {
            var lake = new WaterBody { Slug = "walensee", NameDe = "Walensee", WaterBodyType = WaterBodyType.Lake, Centroid = GeoPoints.Create(47.12, 9.2), IsActive = true };
            var site = Described(lake, "muehlehorn", today.AddDays(-30));
            db.DiveSites.Add(site);
            db.SusvEntries.AddRange(
                Susv(1, SusvTopic.Restriction, site.Id, today, NoticeKind.Closure, until: new DateOnly(2026, 12, 31)),
                Susv(2, SusvTopic.Defibrillator, site.Id, today.AddMinutes(5)),
                Susv(3, SusvTopic.Restriction, site.Id, today.AddDays(-1), NoticeKind.Warning),
                Susv(4, SusvTopic.Restriction, site.Id, today, NoticeKind.Info, until: new DateOnly(2026, 12, 1)),
                Susv(5, SusvTopic.Defibrillator, site.Id, today, status: SusvReviewStatus.Ignored));
            return Seed(db, 8.1m, day: new DateOnly(2026, 12, 12));
        });
        Sql.Sources.Overrides[Instagram] = Answer;

        // Act
        var first = await Command<PublishInstagramCommand, PublishInstagramResult>(new PublishInstagramCommand(Texts, OnlySusv: true));
        var second = await Command<PublishInstagramCommand, PublishInstagramResult>(new PublishInstagramCommand(Texts, OnlySusv: true));

        // Assert
        Assert.Equal((2, 0), (first.Posted, second.Posted));
        var posts = await Sql.Read(db => db.SocialPosts.OrderBy(p => p.Id).Select(p => new { p.Kind, p.DiveSiteSlugs }).ToListAsync());
        Assert.All(posts, p => Assert.Equal((SocialPostKind.Susv, "muehlehorn"), (p.Kind, p.DiveSiteSlugs)));
        var captions = Sql.Sources.Posts.Where(p => p.Url.EndsWith("/42/media", StringComparison.Ordinal)).Select(p => Uri.UnescapeDataString(p.Body.Replace('+', ' '))).ToList();
        var caption = Assert.Single(captions, c => c.Contains("caption=Meldung des SUSV: Tauchverbot 1 (bis 31.12.2026)", StringComparison.Ordinal));
        Assert.Contains("Platz: muehlehorn (Walensee)", caption, StringComparison.Ordinal);
        Assert.Contains("Quelle: SUSV, susv.ch", caption, StringComparison.Ordinal);
    }

    private static SusvEntry Susv(int sourceId, SusvTopic topic, Guid siteId, DateTimeOffset confirmedAt, NoticeKind? kind = null, DateOnly? until = null, SusvReviewStatus status = SusvReviewStatus.Confirmed)
    {
        var id = Guid.CreateVersion7();
        return new SusvEntry
        {
            Id = id, SourceId = sourceId, Topic = topic, Location = GeoPoints.Create(47.12, 9.2), ContentHash = "x", ReviewStatus = status,
            NoticeKind = kind, ValidUntil = until, ReviewedAt = confirmedAt, FirstConfirmedAt = confirmedAt,
            Translations = [new() { Culture = "de", Title = $"Tauchverbot {sourceId}", Text = "Tauchen ist verboten. Grund: Bauarbeiten.", DetailUrl = $"https://susv.ch/de/{sourceId}/" }],
            Sites = [new() { EntryId = id, DiveSiteId = siteId }],
        };
    }

    private static DiveSite Described(WaterBody lake, string slug, DateTimeOffset describedAt) => new()
    {
        Id = Guid.CreateVersion7(), Slug = slug, Name = slug, WaterBody = lake, Location = GeoPoints.Create(47.12, 9.2), Status = DiveSiteStatus.Published,
        FirstDescribedAt = describedAt, MaxDepth = 40,
    };

    private static FillingStation Station(string name, bool initial, DateTimeOffset publishedAt, DateTimeOffset? describedAt, FillingStationStatus status = FillingStationStatus.Published) => new()
    {
        Id = Guid.CreateVersion7(), Slug = name.ToLowerInvariant().Replace(' ', '-').Replace('ä', 'a'), Name = name, Locality = "Horgen", Location = GeoPoints.Create(47.26, 8.6),
        IsInitialStock = initial, FirstPublishedAt = publishedAt, FirstDescribedAt = describedAt, Status = status, Gases = [new() { Gas = FillingGas.Nitrox }],
    };

    private Task<PublishInstagramResult> Publish() =>
        Command<PublishInstagramCommand, PublishInstagramResult>(new PublishInstagramCommand(Texts));

    private static Task Seed(TauchplaetzeDbContext db, decimal index, MediaItem? hero = null, DateOnly? day = null)
    {
        var lake = new WaterBody { Slug = "zuerichsee", NameDe = "Zürichsee", WaterBodyType = WaterBodyType.Lake, Centroid = GeoPoints.Create(47.26, 8.68), IsActive = true };
        var site = new DiveSite { Id = Guid.CreateVersion7(), Slug = "riff-williams", Name = "Riff Williams", WaterBody = lake, Location = GeoPoints.Create(47.3, 8.6), Status = DiveSiteStatus.Published };
        db.DiveSites.Add(site);
        if (hero is not null)
        {
            hero.DiveSiteId = site.Id;
            db.MediaItems.Add(hero);
            site.HeroMediaId = hero.Id;
        }

        db.DailyForecasts.Add(new DailyForecast
        {
            DiveSiteId = site.Id, Date = day ?? new DateOnly(2026, 10, 17), DataLevel = 3, DiveIndex = index, ModelVersion = "rules-1.0",
            SurfaceTemperature = 12.4m, ThermoclineTop = 11m, ThermoclineBottom = 14m, WindBeaufort = 2, VisibilityIndicator = VisibilityIndicator.Good,
        });
        return Task.CompletedTask;
    }
}
