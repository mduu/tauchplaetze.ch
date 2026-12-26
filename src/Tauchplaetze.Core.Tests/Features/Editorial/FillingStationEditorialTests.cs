using System.Net;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Tauchplaetze.Core.Data;
using Tauchplaetze.Core.Data.Entities;
using Tauchplaetze.Core.Features.Accounts;
using Tauchplaetze.Core.Features.Accounts.Commands;
using Tauchplaetze.Core.Features.Accounts.Queries;
using Tauchplaetze.Core.Features.Echolot;
using Tauchplaetze.Core.Features.Echolot.Queries;
using Tauchplaetze.Core.Features.Editorial;
using Tauchplaetze.Core.Features.Editorial.Commands;
using Tauchplaetze.Core.Features.Editorial.Queries;
using Tauchplaetze.Core.Features.FillingStations;
using Tauchplaetze.Core.Features.FillingStations.Commands;
using Tauchplaetze.Core.Features.FillingStations.Queries;
using Tauchplaetze.Core.Features.Media;
using Tauchplaetze.Core.Features.Media.Commands;
using Tauchplaetze.Core.Features.Media.Queries;
using Tauchplaetze.Core.Features.Susv.Commands;
using Tauchplaetze.Core.Features.Translations;
using Tauchplaetze.Core.Features.Translations.Commands;
using Tauchplaetze.Core.Features.WaterBodies.Commands;
using Tauchplaetze.Core.Tests.Features.Forecasts;
using Tauchplaetze.Core.Tests.Features.Media;
using Tauchplaetze.Core.Tests.Sql;

namespace Tauchplaetze.Core.Tests.Features.Editorial;

/// <remarks>Ausgangslage: die 52 Stationen aus der Karte des SUSV, je mit Version 1, ein Admin und eine Mitwirkende «Anna».</remarks>
public class FillingStationEditorialTests(SqlServer sql) : SqlTest(sql)
{
    private const int SevenOceans = 15728;

    [SqlFact]
    public async Task Ein_Vorschlag_zu_einer_Station_ist_erst_nach_der_Freigabe_online_und_die_Adresse_bleibt()
    {
        // Arrange
        var (admin, anna) = await Prepare();
        var station = await Station(SevenOceans);
        var content = ContentOf(station) with { Name = "7Oceans Horgen", Gases = [new(FillingGas.Trimix, [new("de", "nach Absprache"), new("fr", "sur demande")])] };

        // Act
        var proposed = await Propose(anna, station.Id, content);
        var before = await Public(station.Slug);
        var approved = await Command<ApproveRevisionCommand, EditorialResult>(new ApproveRevisionCommand(admin, (await Latest(station.Id)).Id));

        // Assert
        Assert.Equal((2, RevisionStatus.Pending), (proposed.Number, proposed.Status));
        Assert.Equal("7Oceans GmbH", before!.Name);
        Assert.True(approved.Succeeded);
        var after = await Public(station.Slug);
        Assert.Equal(("7Oceans Horgen", FillingGas.Trimix, "nach Absprache"), (after!.Name, after.Gases.Single().Gas, after.Gases.Single().Price));
        await Sql.DeliverMail();
        Assert.Contains(Sql.Mail.Sent, m => m.To == "anna@example.org" && m.Body.Contains($"/de/fuellstationen/{station.Slug}", StringComparison.Ordinal));
    }

    [SqlFact]
    public async Task Zieht_jemand_den_Vorschlag_waehrend_der_Freigabe_zurueck_geht_nichts_online()
    {
        // Arrange
        var (admin, anna) = await Prepare();
        var station = await Station(SevenOceans);
        var photo = (await Upload(anna, station.Id, MediaSection.Station)).MediaId!.Value;
        await Propose(anna, station.Id, ContentOf(station) with { Name = "7Oceans Horgen", Media = [new(photo, MediaSection.Station)] });
        var proposal = await Latest(station.Id);
        Sql.Revisions.OnNextLoad = () => Command<WithdrawRevisionCommand, EditorialResult>(new WithdrawRevisionCommand(anna, proposal.Id));

        // Act
        var approved = await Command<ApproveRevisionCommand, EditorialResult>(new ApproveRevisionCommand(admin, proposal.Id));

        // Assert
        Assert.Equal([EditorialError.Conflict], approved.Errors);
        Assert.Equal(RevisionStatus.Withdrawn, (await Latest(station.Id)).Status);
        Assert.Equal("7Oceans GmbH", (await Public(station.Slug))!.Name);
        Assert.Empty(Sql.Media.Public);
    }

    [SqlFact]
    public async Task Feste_Oeffnungszeiten_gehen_mit_der_Version_online_und_kommen_beim_Wiederherstellen_zurueck()
    {
        // Arrange
        var (admin, _) = await Prepare();
        var station = await Station(SevenOceans);
        var original = ContentOf(station);
        var plan = new OpeningHours(false, [new(DayOfWeek.Monday, [new(new(9, 0), new(12, 0))])], []);

        // Act
        var invalid = await Propose(admin, station.Id, original with { FillingPlan = plan with { Week = [new(DayOfWeek.Monday, [new(new(12, 0), new(9, 0))])] } });
        await Propose(admin, station.Id, original with { FillingPlan = plan, ShopPlan = new OpeningHours(false, [], []) });
        var planned = await Latest(station.Id);
        var online = await Public(station.Slug);
        await Propose(admin, station.Id, original);
        var removed = await Public(station.Slug);
        await Command<RestoreFillingStationRevisionCommand, EditorialResult>(new RestoreFillingStationRevisionCommand(admin, station.Id, planned.Number));
        var restored = await Public(station.Slug);

        // Assert
        Assert.Equal([EditorialError.InvalidOpeningHours], invalid.Errors);
        Assert.Equal((DayOfWeek.Monday, new TimeOnly(9, 0)), (online!.FillingPlan!.Week.Single().Day, online.FillingPlan.Week.Single().Windows.Single().From));
        Assert.Null(online.ShopPlan);
        Assert.Equal(8, online.OpenDays!.Count);
        Assert.Null(removed!.FillingPlan);
        Assert.Single(restored!.FillingPlan!.Week);
    }

    [SqlFact]
    public async Task Eine_vorgeschlagene_Station_ist_bis_zur_Freigabe_nicht_oeffentlich_und_bekommt_den_Kanton_auch_ohne_faelligen_Abgleich()
    {
        // Arrange
        var (admin, anna) = await Prepare();
        var content = ContentOf(await Station(SevenOceans)) with { Name = "Neu", Latitude = 47.1, Longitude = 8.2 };

        // Act
        var proposed = await Command<ProposeFillingStationCommand, EditorialResult>(new ProposeFillingStationCommand(anna, content, null));
        var before = await Public("neu-2");
        await Command<ApproveRevisionCommand, EditorialResult>(new ApproveRevisionCommand(admin, (await Latest(proposed.FillingStationId!.Value)).Id));
        var sync = await Command<ImportSusvFillingStationsCommand, ImportSusvFillingStationsResult>(new ImportSusvFillingStationsCommand());

        // Assert
        Assert.Null(before);
        Assert.Equal((true, 1, true), (sync.NotDue, sync.Cantons, sync.ChangedPublicPages));
        var station = await Read(d => d.FillingStations.AsNoTracking().SingleAsync(s => s.Id == proposed.FillingStationId));
        Assert.Equal((FillingStationStatus.Published, "ZH", false), (station.Status, station.Canton, station.IsInitialStock));
        Assert.NotNull(await Public("neu-2"));
    }

    [SqlFact]
    public async Task Eine_Station_erscheint_im_Echolot_am_Tag_ihrer_ersten_Angaben_zum_Fuellen_Kontakt_und_spaetere_Aenderungen_nicht()
    {
        // Arrange
        var (admin, _) = await Prepare();
        var station = await Station(SevenOceans);
        var content = ContentOf(station) with { WebsiteUrl = "https://example.org/" };
        Sql.Time.Now = new DateTimeOffset(2026, 12, 26, 9, 0, 0, TimeSpan.Zero);
        await Propose(admin, station.Id, content);
        var withContact = await StationNews();
        Sql.Time.Now = Sql.Time.Now.AddDays(1);
        await Propose(admin, station.Id, content with { Gases = [new(FillingGas.Air, [new("de", "CHF 8.–")])] });
        Sql.Time.Now = Sql.Time.Now.AddDays(1);
        await Propose(admin, station.Id, content with { Gases = [new(FillingGas.Air, [new("de", "CHF 9.–")])] });

        // Act
        var news = await StationNews();

        // Assert
        Assert.Empty(withContact);
        var entry = Assert.Single(news);
        Assert.Equal((new DateOnly(2026, 12, 27), station.Slug), (entry.Date, Assert.Single(entry.Stations).Slug));
    }

    [SqlFact]
    public async Task Eine_neue_Station_erscheint_im_Echolot_erst_nach_der_Freigabe_auch_ohne_Angaben_zum_Fuellen()
    {
        // Arrange
        var (admin, anna) = await Prepare();
        var content = ContentOf(await Station(SevenOceans)) with { Name = "Neu", Latitude = 47.1, Longitude = 8.2 };
        Sql.Time.Now = new DateTimeOffset(2026, 12, 26, 9, 0, 0, TimeSpan.Zero);
        var proposed = await Command<ProposeFillingStationCommand, EditorialResult>(new ProposeFillingStationCommand(anna, content, null));

        // Act
        var before = await StationNews();
        await Command<ApproveRevisionCommand, EditorialResult>(new ApproveRevisionCommand(admin, (await Latest(proposed.FillingStationId!.Value)).Id));
        var after = await StationNews();

        // Assert
        Assert.Empty(before);
        Assert.Equal("Neu", Assert.Single(Assert.Single(after).Stations).Name);
    }

    [SqlFact]
    public async Task Eine_schon_frueher_beschriebene_Station_und_eine_nur_mit_maschinell_uebersetztem_Text_erscheinen_nicht_im_Echolot()
    {
        // Arrange
        var (admin, _) = await Prepare();
        var described = await Station(SevenOceans);
        await Sql.Arrange(async db => (await db.FillingStations.Include(s => s.Gases).SingleAsync(s => s.Id == described.Id)).Gases.Add(new() { Gas = FillingGas.Air, Price = "CHF 8.–" }));
        var translated = await Read(d => d.FillingStations.AsNoTracking().Include(s => s.Gases).FirstAsync(s => s.Id != described.Id && s.FillingPlan == null));
        var french = new StationTexts("fr", null, null, null, null, "Sonner à la porte.", null, IsMachineTranslated: true);
        await Sql.Arrange(db =>
        {
            db.MachineTranslations.Add(new MachineTranslation
            {
                Id = Guid.CreateVersion7(), SourceCulture = "de", TargetCulture = "fr", SourceHash = $"{1:D64}", ResultHash = StationTextFields.HashOf(french), ResultJson = "{}", Model = "test",
            });
            return Task.CompletedTask;
        });
        Sql.Time.Now = new DateTimeOffset(2026, 12, 26, 9, 0, 0, TimeSpan.Zero);

        // Act
        await Propose(admin, described.Id, ContentOf(described) with { Gases = [new(FillingGas.Air, [new("de", "CHF 9.–")])] });
        await Propose(admin, translated.Id, ContentOf(translated) with { Translations = [french] });

        // Assert
        Assert.Equal("CHF 9.–", (await Station(SevenOceans)).Gases.Single().Price);
        Assert.Equal("Sonner à la porte.", await Read(d => d.FillingStations.Where(s => s.Id == translated.Id).SelectMany(s => s.Translations).Where(t => t.Culture == "fr").Select(t => t.Instructions).SingleAsync()));
        Assert.Empty(await StationNews());
    }

    private async Task<List<EcholotEntry>> StationNews() =>
        [.. (await Query<GetEcholotQuery, EcholotReport>(new GetEcholotQuery("de"))).Entries.Where(e => e.Kind == EcholotEntryKind.FillingStations)];

    [SqlFact]
    public async Task Der_Abgleich_legt_nur_bei_einer_Aenderung_eine_Version_mit_Herkunft_SUSV_an_und_laesst_Werte_der_Redaktion()
    {
        // Arrange
        var (admin, _) = await Prepare();
        var station = await Station(SevenOceans);
        await Propose(admin, station.Id, ContentOf(station) with { Name = "7Oceans Horgen" });
        SusvSends("\"title\": \"7Oceans GmbH\"", "\"title\": \"7Oceans AG\"");
        await Import();
        SusvSends("https://www.7oceans.ch\"", "https://7oceans.ch/fuellen\"");

        // Act
        await Import();
        await Import();

        // Assert
        var after = await Station(SevenOceans);
        Assert.Equal(("7Oceans Horgen", "https://7oceans.ch/fuellen"), (after.Name, after.WebsiteUrl));
        var revisions = await Revisions(station.Id);
        Assert.Equal(
            [(1, RevisionOrigin.InitialStock, null), (2, RevisionOrigin.Account, admin), (3, RevisionOrigin.Susv, (string?)null)],
            revisions.Select(r => (r.Number, r.Origin, r.ReviewerId)));
        Assert.All(revisions, r => Assert.Equal(RevisionStatus.Approved, r.Status));
        Assert.Equal(52 + 2, await Read(d => d.FillingStationRevisions.CountAsync()));
    }

    [SqlFact]
    public async Task Ein_abgelehnter_neuer_Eintrag_des_SUSV_kommt_ins_Archiv_und_auch_nach_einer_Aenderung_nicht_wieder()
    {
        // Arrange
        var (admin, _) = await Prepare();
        SusvAdds((999001, "Neue Füllstation am See"));
        await Import();
        var station = await Station(999001);
        var waiting = await Latest(station.Id);

        // Act
        await Command<RejectRevisionCommand, EditorialResult>(new RejectRevisionCommand(admin, waiting.Id, "Gibt es nicht mehr."));
        SusvAdds((999001, "Neue Füllstation Horgen"));
        var next = await Import();

        // Assert
        Assert.Equal((RevisionStatus.Pending, RevisionOrigin.Susv), (waiting.Status, waiting.Origin));
        Assert.Equal((0, FillingStationStatus.Archived), (next.New, (await Station(999001)).Status));
        Assert.Equal(RevisionStatus.Rejected, (await Revisions(station.Id)).Single().Status);
    }

    [SqlFact]
    public async Task Bricht_der_Abgleich_ab_holt_der_naechste_Tag_den_Rest_nach_und_die_Mail_nennt_alle_neuen_Stationen()
    {
        // Arrange
        await Prepare();
        SusvAdds((999001, "Erste neue Station"), (999002, "Zweite neue Station"));
        Sql.Time.Now = new DateTimeOffset(2026, 10, 19, 4, 30, 0, TimeSpan.Zero);
        Sql.Revisions.SavesUntilOutage = 1;
        await Assert.ThrowsAsync<IOException>(Due);
        Sql.Revisions.SavesUntilOutage = null;
        Sql.Time.Now = Sql.Time.Now.AddDays(1);

        // Act
        var tuesday = await Due();
        var wednesday = await Due();

        // Assert
        Assert.Equal((false, 1, true), (tuesday.NotDue, tuesday.New, wednesday.NotDue));
        await Sql.DeliverMail();
        var mail = WebUtility.HtmlDecode(Assert.Single(Sql.Mail.Sent, m => m.To == "admin@example.org").Body);
        Assert.Contains("Erste neue Station", mail, StringComparison.Ordinal);
        Assert.Contains("Zweite neue Station", mail, StringComparison.Ordinal);

        Task<ImportSusvFillingStationsResult> Due() =>
            Command<ImportSusvFillingStationsCommand, ImportSusvFillingStationsResult>(new ImportSusvFillingStationsCommand());
    }

    [SqlFact]
    public async Task Ein_abgelehnter_Eintrag_des_SUSV_laesst_sich_wiederherstellen_und_zurueckholen()
    {
        // Arrange
        var (admin, _) = await Prepare();
        SusvAdds((999001, "Neue Füllstation am See"));
        await Import();
        var station = await Station(999001);
        await Command<RejectRevisionCommand, EditorialResult>(new RejectRevisionCommand(admin, (await Latest(station.Id)).Id, "Irrtum"));

        // Act
        await Command<RestoreFillingStationRevisionCommand, EditorialResult>(new RestoreFillingStationRevisionCommand(admin, station.Id, 1));
        var back = await Archive(admin, station.Id, false);

        // Assert
        Assert.True(back.Succeeded);
        Assert.NotNull(await Public(station.Slug));
    }

    [SqlFact]
    public async Task Ein_erster_Vorschlag_ohne_Basis_gilt_als_veraltet_sobald_eine_andere_Version_freigegeben_ist()
    {
        // Arrange
        var (admin, _) = await Prepare();
        SusvAdds((999001, "Neue Füllstation am See"));
        await Import();
        var station = await Station(999001);
        var before = await Pending();

        // Act
        await Command<ProposeFillingStationChangeCommand, EditorialResult>(new ProposeFillingStationChangeCommand(admin, station.Id, 1, ContentOf(station) with { Name = "Horgen" }, null));

        // Assert
        Assert.False(Assert.Single(before).BaseIsOutdated);
        Assert.True(Assert.Single(await Pending()).BaseIsOutdated);

        Task<IReadOnlyList<PendingRevision>> Pending() => Query<GetPendingRevisionsQuery, IReadOnlyList<PendingRevision>>(new GetPendingRevisionsQuery(admin));
    }

    [SqlFact]
    public async Task Aendert_der_SUSV_einen_wartenden_Eintrag_ersetzt_die_neue_Version_die_alte_und_die_Freigabe_macht_ihn_oeffentlich()
    {
        // Arrange
        var (admin, _) = await Prepare();
        SusvAdds((999001, "Neue Füllstation am See"));
        await Import();
        SusvAdds((999001, "Neue Füllstation Horgen"));
        await Import();
        var station = await Station(999001);

        // Act
        await Command<ApproveRevisionCommand, EditorialResult>(new ApproveRevisionCommand(admin, (await Latest(station.Id)).Id));

        // Assert
        Assert.Equal([RevisionStatus.Withdrawn, RevisionStatus.Approved], (await Revisions(station.Id)).Select(r => r.Status));
        Assert.Equal("Neue Füllstation Horgen", (await Public(station.Slug))!.Name);
    }

    [SqlFact]
    public async Task Aendert_die_Moderation_eine_Station_waehrend_des_Abgleichs_bleibt_ihre_Aenderung_und_die_uebrigen_laufen_weiter()
    {
        // Arrange
        await Command<SeedWaterBodiesCommand, SeedWaterBodiesResult>(new SeedWaterBodiesCommand());
        var admin = await Admin();
        Sql.Sources.OnRequest = url =>
        {
            if (url.Contains("geometry=8.597442", StringComparison.Ordinal))
            {
                Sql.Sources.OnRequest = null;
                Task.Run(async () =>
                {
                    var station = await Station(SevenOceans);
                    await Propose(admin, station.Id, ContentOf(station) with { Name = "7Oceans Horgen" });
                }).GetAwaiter().GetResult();
            }
        };

        // Act
        var result = await Import();

        // Assert
        var stations = await Read(d => d.FillingStations.AsNoTracking().ToListAsync());
        Assert.Equal((52, 51), (result.New, result.Cantons));
        Assert.Equal(("7Oceans Horgen", null), (stations.Single(s => s.SusvId == SevenOceans).Name, stations.Single(s => s.SusvId == SevenOceans).Canton));
    }

    [SqlFact]
    public async Task Jede_Station_des_Erstbestands_bekommt_genau_eine_freigegebene_Version()
    {
        // Arrange
        var seeded = await Command<SeedFillingStationsCommand, SeedFillingStationsResult>(new SeedFillingStationsCommand());

        // Act
        var first = await Backfill();
        var second = await Backfill();

        // Assert
        Assert.Equal((seeded.Added, 0), (first.Added, second.Added));
        var revisions = await Read(d => d.FillingStationRevisions.AsNoTracking().ToListAsync());
        Assert.All(revisions, r => Assert.Equal((1, RevisionStatus.Approved, RevisionOrigin.InitialStock), (r.Number, r.Status, r.Origin)));
    }

    [SqlFact]
    public async Task Wiederherstellen_bringt_den_alten_Inhalt_als_neue_Version_und_die_veroeffentlichte_laesst_sich_nicht_schwaerzen()
    {
        // Arrange
        var (admin, _) = await Prepare();
        var station = await Station(SevenOceans);
        await Propose(admin, station.Id, ContentOf(station) with { Name = "Falsch" });

        // Act
        var restored = await Command<RestoreFillingStationRevisionCommand, EditorialResult>(new RestoreFillingStationRevisionCommand(admin, station.Id, 1));
        var redactWrong = await Command<RedactFillingStationRevisionCommand, EditorialResult>(new RedactFillingStationRevisionCommand(admin, station.Id, 2));
        var redactPublished = await Command<RedactFillingStationRevisionCommand, EditorialResult>(new RedactFillingStationRevisionCommand(admin, station.Id, 3));
        var restoreRedacted = await Command<RestoreFillingStationRevisionCommand, EditorialResult>(new RestoreFillingStationRevisionCommand(admin, station.Id, 2));

        // Assert
        Assert.Equal((3, "7Oceans GmbH"), (restored.Number, (await Public(station.Slug))!.Name));
        Assert.True(redactWrong.Succeeded);
        Assert.Equal([EditorialError.PublishedRevision], redactPublished.Errors);
        Assert.Equal([EditorialError.RedactedRevision], restoreRedacted.Errors);
    }

    [SqlFact]
    public async Task Eine_archivierte_Station_ist_offline_und_laesst_sich_nur_mit_freigegebener_Version_zurueckholen()
    {
        // Arrange
        var (admin, _) = await Prepare();
        SusvAdds((999001, "Neue Füllstation am See"));
        await Import();
        var rejected = await Station(999001);
        await Command<RejectRevisionCommand, EditorialResult>(new RejectRevisionCommand(admin, (await Latest(rejected.Id)).Id, ""));
        var station = await Station(SevenOceans);

        // Act
        await Archive(admin, station.Id, true);
        var offline = await Public(station.Slug);
        await Archive(admin, station.Id, false);
        var withoutVersion = await Archive(admin, rejected.Id, false);

        // Assert
        Assert.Null(offline);
        Assert.NotNull(await Public(station.Slug));
        Assert.Equal([EditorialError.NotFound], withoutVersion.Errors);
    }

    [SqlFact]
    public async Task Nur_das_Haekchen_setzt_das_Datum_der_Pruefung_auf_den_Tag_des_Vorschlags()
    {
        // Arrange
        var (admin, anna) = await Prepare();
        var station = await Station(SevenOceans);
        await Propose(admin, station.Id, ContentOf(station) with { Name = "7Oceans Horgen" });
        var withoutCheck = (await Station(SevenOceans)).CheckedAt;
        var content = ContentOf(await Station(SevenOceans));
        var day = DateOnly.FromDateTime(Sql.Time.Now.Date);
        await Command<ProposeFillingStationChangeCommand, EditorialResult>(new ProposeFillingStationChangeCommand(anna, station.Id, 2, content, null, ConfirmsCheck: true));
        Sql.Time.Now = Sql.Time.Now.AddDays(3);

        // Act
        await Command<ApproveRevisionCommand, EditorialResult>(new ApproveRevisionCommand(admin, (await Latest(station.Id)).Id));

        // Assert
        Assert.Null(withoutCheck);
        Assert.Equal(day, (await Station(SevenOceans)).CheckedAt);
    }

    [SqlFact]
    public async Task Den_Vermerk_des_SUSV_entfernt_nur_ein_Admin_auch_ein_Vorschlag_und_Wiederherstellen_aendern_ihn_nicht()
    {
        // Arrange
        var (admin, anna) = await Prepare();
        var station = await Station(SevenOceans);

        // Act
        await Propose(anna, station.Id, ContentOf(station) with { Name = "Anna", SusvAttributionRemoved = true });
        await Command<ApproveRevisionCommand, EditorialResult>(new ApproveRevisionCommand(admin, (await Latest(station.Id)).Id));
        var afterProposal = (await Station(SevenOceans)).SusvAttributionRemoved;
        await Propose(admin, station.Id, ContentOf(await Station(SevenOceans)) with { SusvAttributionRemoved = true });
        var restored = await Command<RestoreFillingStationRevisionCommand, EditorialResult>(new RestoreFillingStationRevisionCommand(admin, station.Id, 1));

        // Assert
        Assert.False(afterProposal);
        Assert.True(restored.Succeeded);
        Assert.True((await Station(SevenOceans)).SusvAttributionRemoved);
    }

    [SqlTheory]
    [InlineData("javascript:alert(1)", null, EditorialError.InvalidLink)]
    [InlineData("www.7oceans.ch", null, EditorialError.InvalidLink)]
    [InlineData("https://www.7oceans.ch@boese.example/", null, EditorialError.InvalidLink)]
    [InlineData("https://www.7oceans.ch", "0123456789012345678901234567890", EditorialError.InvalidStationDetails)]
    public async Task Ungueltige_Angaben_ergeben_keine_Version(string website, string? phone, EditorialError expected)
    {
        // Arrange
        var (_, anna) = await Prepare();
        var station = await Station(SevenOceans);

        // Act
        var result = await Propose(anna, station.Id, ContentOf(station) with { WebsiteUrl = website, Phone = phone });

        // Assert
        Assert.Equal([expected], result.Errors);
        Assert.Single(await Revisions(station.Id));
    }

    [SqlTheory]
    [InlineData(null, "fuellen@example.org", null, false, EditorialError.ContactNotConfirmed)]
    [InlineData(null, null, "044 000 00 00", false, EditorialError.ContactNotConfirmed)]
    [InlineData(null, "fuellen@example.org?cc=alle@example.org", null, true, EditorialError.InvalidContact)]
    [InlineData("https://example.org/kontakt", null, "044 000 00 00", true, EditorialError.InvalidContact)]
    [InlineData("https://example.org/kontakt", "fuellen@example.org", null, true, EditorialError.InvalidContact)]
    public async Task Kontakt_ist_ein_Link_oder_eine_bestaetigte_Angabe_zu_E_Mail_und_Telefon(string? link, string? email, string? phone, bool confirmed, EditorialError expected)
    {
        // Arrange
        var (admin, _) = await Prepare();
        var station = await Station(SevenOceans);

        // Act
        var result = await Propose(admin, station.Id, ContentOf(station) with { ContactUrl = link, Email = email, Phone = phone }, confirmed);

        // Assert
        Assert.Equal([expected], result.Errors);
    }

    [SqlFact]
    public async Task E_Mail_und_Telefon_gibt_es_nur_auf_Klick_nie_in_den_oeffentlichen_Versionen_und_unveraendert_ohne_neue_Bestaetigung()
    {
        // Arrange
        var (admin, _) = await Prepare();
        var station = await Station(SevenOceans);
        var content = ContentOf(station) with { Email = "fuellen@example.org", Phone = "044 000 00 00" };
        await Propose(admin, station.Id, content);

        // Act
        var unchanged = await Propose(admin, station.Id, content with { Name = "7Oceans Horgen" }, confirmsContact: false);
        var detail = await Query<GetFillingStationQuery, FillingStationDetail?>(new GetFillingStationQuery(station.Slug, "de"));
        var contact = await Query<GetFillingStationContactQuery, FillingStationContact?>(new GetFillingStationContactQuery(station.Slug));
        var history = await Query<GetPublicStationRevisionsQuery, PublicStationRevisions?>(new GetPublicStationRevisionsQuery(station.Slug, 2));

        // Assert
        Assert.True(unchanged.Succeeded);
        Assert.Equal((true, true), (detail!.HasEmail, detail.HasPhone));
        Assert.Equal(new FillingStationContact("fuellen@example.org", "044 000 00 00", "0440000000"), contact);
        Assert.Equal([new("Email", null, "Hidden"), new("Phone", null, "Hidden")], history!.Changes!.Where(c => c.Field is "Email" or "Phone"));
    }

    [SqlFact]
    public async Task Wiederherstellen_bringt_ein_entferntes_Telefon_nicht_zurueck()
    {
        // Arrange
        var (admin, _) = await Prepare();
        var station = await Station(SevenOceans);
        await Propose(admin, station.Id, ContentOf(station) with { Phone = "044 000 00 00" });
        await Propose(admin, station.Id, ContentOf(station));

        // Act
        var result = await Command<RestoreFillingStationRevisionCommand, EditorialResult>(new RestoreFillingStationRevisionCommand(admin, station.Id, 2));

        // Assert
        Assert.True(result.Succeeded);
        Assert.Null((await Station(SevenOceans)).Phone);
    }

    [SqlTheory]
    [InlineData(null, null)]
    [InlineData("fuellen@example.org", "fuellen@example.org")]
    public async Task Die_Freigabe_eines_aelteren_Vorschlags_bringt_ein_entferntes_Telefon_nicht_zurueck(string? newEmail, string? expectedEmail)
    {
        // Arrange
        var (admin, anna) = await Prepare();
        var station = await Station(SevenOceans);
        var withPhone = ContentOf(station) with { Phone = "044 000 00 00" };
        await Propose(admin, station.Id, withPhone);
        await Propose(anna, station.Id, withPhone with { Name = "Neuer Name", Email = newEmail });
        var proposal = await Latest(station.Id);
        await Propose(admin, station.Id, ContentOf(station));

        // Act
        var result = await Command<ApproveRevisionCommand, EditorialResult>(new ApproveRevisionCommand(admin, proposal.Id));
        var approved = await Station(SevenOceans);
        var editing = await Query<GetFillingStationForEditingQuery, FillingStationForEditing?>(new GetFillingStationForEditingQuery(station.Id));

        // Assert
        Assert.True(result.Succeeded);
        Assert.Equal(("Neuer Name", expectedEmail, null), (approved.Name, approved.Email, approved.Phone));
        Assert.Null(editing!.Content.Phone);
    }

    [SqlFact]
    public async Task Die_Limite_offener_Vorschlaege_zaehlt_Plaetze_und_Stationen_zusammen()
    {
        // Arrange
        var (admin, anna) = await Prepare();
        await ProposeSite(admin, anna);
        var station = await Station(SevenOceans);
        for (var i = 0; i < 19; i++)
        {
            await Propose(anna, station.Id, ContentOf(station) with { Name = $"Name {i}" });
        }

        // Act
        var result = await Propose(anna, station.Id, ContentOf(station) with { Name = "Einer zu viel" });

        // Assert
        Assert.Equal([EditorialError.TooManyPending], result.Errors);
    }

    [SqlFact]
    public async Task Sperre_Auskunft_und_Loeschung_eines_Kontos_erfassen_Versionen_von_Plaetzen_und_Stationen()
    {
        // Arrange
        var (admin, anna) = await Prepare();
        await ProposeSite(admin, anna);
        var station = await Station(SevenOceans);
        await Propose(anna, station.Id, ContentOf(station) with { Name = "Vorschlag" });

        var mine = await Query<GetMyProposalsQuery, IReadOnlyList<MyProposal>>(new GetMyProposalsQuery(anna));

        // Act
        await Command<BlockAccountCommand, AccountResult>(new BlockAccountCommand(admin, anna, true));
        var data = await Query<GetPersonalDataQuery, PersonalData?>(new GetPersonalDataQuery(anna));
        await Command<DeleteAccountCommand, AccountResult>(new DeleteAccountCommand(anna));

        // Assert
        Assert.Equal([RevisionSubject.DiveSite, RevisionSubject.FillingStation], mine.Select(p => p.Subject).Order());
        Assert.Equal([RevisionSubject.DiveSite, RevisionSubject.FillingStation], data!.Contributions.Select(c => c.Subject).Order());
        Assert.All(data.Contributions, c => Assert.Equal(RevisionStatus.Rejected, c.Status));
        Assert.Equal(0, await Read(d => d.DiveSiteRevisions.CountAsync(r => r.AuthorId == anna)) + await Read(d => d.FillingStationRevisions.CountAsync(r => r.AuthorId == anna)));
    }

    [SqlFact]
    public async Task Die_Moderation_sieht_Vorschlaege_zu_Plaetzen_und_Stationen_in_einer_Liste_mit_Vergleich()
    {
        // Arrange
        var (admin, anna) = await Prepare();
        await ProposeSite(admin, anna);
        Sql.Time.Now = Sql.Time.Now.AddMinutes(1);
        var station = await Station(SevenOceans);
        await Propose(anna, station.Id, ContentOf(station) with { Name = "7Oceans Horgen", Gases = [new(FillingGas.Nitrox, [new("de", "CHF 12.–")])] });
        await Propose(admin, station.Id, ContentOf(station) with { Phone = "044 000 00 00" });

        // Act
        var pending = await Query<GetPendingRevisionsQuery, IReadOnlyList<PendingRevision>>(new GetPendingRevisionsQuery(admin));
        var changes = await Query<CompareRevisionsQuery, IReadOnlyList<FieldChange>?>(new CompareRevisionsQuery(station.Id, 1, 2, admin, RevisionSubject.FillingStation));

        // Assert
        Assert.Equal([(RevisionSubject.DiveSite, false), (RevisionSubject.FillingStation, true)], pending.Select(p => (p.Subject, p.BaseIsOutdated)));
        Assert.Equal(
            [new("Name", "7Oceans GmbH", "7Oceans Horgen"), new("Gases", null, "Nitrox"), new("Price.Nitrox.de", null, "CHF 12.–")],
            changes!.Where(c => c.Field is "Name" or "Gases" or "Price.Nitrox.de"));
        Assert.Empty(await Query<GetPendingRevisionsQuery, IReadOnlyList<PendingRevision>>(new GetPendingRevisionsQuery(anna)));
        Assert.Empty(await Query<GetFillingStationsForEditingQuery, IReadOnlyList<EditableFillingStation>>(new GetFillingStationsForEditingQuery(anna)));
    }

    [SqlFact]
    public async Task Ueber_neue_und_entfernte_Stationen_des_SUSV_geht_eine_Mail_an_die_Moderation_nicht_ueber_den_Erstbestand()
    {
        // Arrange
        await Prepare();
        await Sql.DeliverMail();
        var afterInitial = Sql.Mail.Sent.Count(m => m.To == "admin@example.org");
        SusvAdds((999001, "Neue Füllstation am See"));
        Sql.Time.Now = Sql.Time.Now.AddDays(1);

        // Act
        await Import();
        var node = JsonNode.Parse(SusvMap())!;
        var entries = node["content"]!["entries"]!.AsArray();
        entries.Remove(entries.Single(e => (int)e!["id"]! == SevenOceans));
        Sql.Sources.SusvMaps["fillingstation-de"] = node.ToJsonString();
        for (var week = 0; week < 3; week++)
        {
            Sql.Time.Now = Sql.Time.Now.AddDays(7);
            await Import();
        }

        // Assert
        await Sql.DeliverMail();
        Assert.Equal(0, afterInitial);
        var mails = Sql.Mail.Sent.Where(m => m.To == "admin@example.org").Select(m => WebUtility.HtmlDecode(m.Body)).ToList();
        Assert.Equal(2, mails.Count);
        Assert.Contains("Neue Füllstation am See", mails[0], StringComparison.Ordinal);
        Assert.Contains("7Oceans GmbH", mails[1], StringComparison.Ordinal);
        Assert.All(mails, m => Assert.Contains("/admin/fuellstationen", m, StringComparison.Ordinal));
    }

    [SqlFact]
    public async Task Bearbeitet_wird_die_freigegebene_Version_bei_einem_Entwurf_der_wartende_Vorschlag_und_nach_einer_Ablehnung_nichts()
    {
        // Arrange
        var (admin, anna) = await Prepare();
        SusvAdds((999001, "Neue Füllstation am See"));
        await Import();
        var draft = await Station(999001);
        var station = await Station(SevenOceans);
        await Propose(anna, station.Id, ContentOf(station) with { Name = "Vorschlag" });

        // Act
        var published = await Editing(station.Id);
        var waiting = await Editing(draft.Id);
        await Command<RejectRevisionCommand, EditorialResult>(new RejectRevisionCommand(admin, (await Latest(draft.Id)).Id, ""));
        var rejected = await Editing(draft.Id);
        var draftBySlug = await Query<GetFillingStationForEditingQuery, FillingStationForEditing?>(new GetFillingStationForEditingQuery(null, draft.Slug));

        // Assert
        Assert.Equal((1, "7Oceans GmbH"), (published!.BaseNumber, published.Content.Name));
        Assert.Equal("Neue Füllstation am See", waiting!.Content.Name);
        Assert.Null(rejected);
        Assert.Null(draftBySlug);

        Task<FillingStationForEditing?> Editing(Guid id) => Query<GetFillingStationForEditingQuery, FillingStationForEditing?>(new GetFillingStationForEditingQuery(id));
    }

    [SqlFact]
    public async Task Die_oeffentlichen_Versionen_zeigen_nur_Freigegebenes_ohne_Namen_und_ohne_Geschwaerztes()
    {
        // Arrange
        var (admin, anna) = await Prepare();
        var station = await Station(SevenOceans);
        await Propose(admin, station.Id, ContentOf(station) with { Name = "Falsch" });
        await Propose(admin, station.Id, ContentOf(station) with { Name = "7Oceans Horgen" });
        await Propose(anna, station.Id, ContentOf(station) with { Name = "Wartet" });
        var before = await History(2);
        await Command<RedactFillingStationRevisionCommand, EditorialResult>(new RedactFillingStationRevisionCommand(admin, station.Id, 2));

        // Act
        var after = await History(3);

        // Assert
        Assert.Equal([3, 2, 1], before!.History.Revisions.Select(r => r.Number));
        Assert.Equal([new FieldChange("Name", "7Oceans GmbH", "Falsch")], before.Changes!.Where(c => c.Field == "Name"));
        Assert.Equal([3, 1], after!.History.Revisions.Select(r => r.Number));
        Assert.All(after.History.Revisions, r => Assert.Null(r.AuthorName));
        Assert.Null(after.Changes);

        Task<PublicStationRevisions?> History(int number) => Query<GetPublicStationRevisionsQuery, PublicStationRevisions?>(new GetPublicStationRevisionsQuery(station.Slug, number));
    }

    [SqlFact]
    public async Task Uebersetzte_Texte_und_Preise_erscheinen_in_ihrer_Sprache_mit_Vermerk_und_ein_geaenderter_Text_verliert_ihn()
    {
        // Arrange
        var (admin, _) = await Prepare();
        var station = await Station(SevenOceans);
        var german = new StationTexts("de", "Rund um die Uhr", null, null, null, null, null);
        var translated = await Command<TranslateStationTextsCommand, StationTranslationResult>(
            new TranslateStationTextsCommand(admin, german, new Dictionary<string, string> { ["Air"] = "CHF 8.–" }, "fr"));
        var content = ContentOf(station) with
        {
            Gases = [new(FillingGas.Air, [new("de", "CHF 8.–"), new("fr", translated.Prices["Air"])])],
            Translations = [german, translated.Texts!],
        };

        // Act
        await Propose(admin, station.Id, content);
        var french = await Query<GetFillingStationQuery, FillingStationDetail?>(new GetFillingStationQuery(station.Slug, "fr"));
        await Propose(admin, station.Id, content with { Translations = [german, translated.Texts! with { FillingHours = "24 h sur 24" }] });
        var edited = await Query<GetFillingStationQuery, FillingStationDetail?>(new GetFillingStationQuery(station.Slug, "fr"));

        // Assert
        Assert.Equal((translated.Texts!.FillingHours, translated.Prices["Air"], true), (french!.FillingHours, french.Gases.Single().Price, french.MachineTranslated));
        Assert.Equal(("24 h sur 24", false), (edited!.FillingHours, edited.MachineTranslated));
        Assert.Equal("CHF 8.–", (await Query<GetFillingStationQuery, FillingStationDetail?>(new GetFillingStationQuery(station.Slug, "it")))!.Gases.Single().Price);
    }

    [SqlFact]
    public async Task Fotos_einer_Station_sind_erst_nach_der_Freigabe_oeffentlich_und_bleiben_beim_Abgleich_mit_dem_SUSV()
    {
        // Arrange
        var (admin, anna) = await Prepare();
        var station = await Station(SevenOceans);
        var entrance = (await Upload(anna, station.Id, MediaSection.Station)).MediaId!.Value;
        var prices = (await Upload(anna, station.Id, MediaSection.PriceList)).MediaId!.Value;

        // Act
        await Propose(anna, station.Id, ContentOf(station) with { Media = [new(prices, MediaSection.PriceList), new(entrance, MediaSection.Station)], HeroMediaId = entrance });
        var proposal = await Latest(station.Id);
        var before = await Photos(station.Slug);
        var compared = await Query<CompareRevisionMediaQuery, IReadOnlyList<RevisionPhoto>>(
            new CompareRevisionMediaQuery(admin, station.Id, proposal.BaseNumber, proposal.Number, "/{id}/{file}", RevisionSubject.FillingStation));
        await Command<ApproveRevisionCommand, EditorialResult>(new ApproveRevisionCommand(admin, proposal.Id));
        SusvSends("7Oceans GmbH", "7Oceans AG");
        Sql.Time.Now = Sql.Time.Now.AddDays(8);
        await Import();

        // Assert
        Assert.Empty(before.Photos);
        Assert.Equal([(prices, PhotoChange.Added, false), (entrance, PhotoChange.Added, true)], compared.Select(p => (p.MediaId, p.Change, p.IsHero)));
        Assert.Equal(RevisionOrigin.Susv, (await Latest(station.Id)).Origin);
        var after = await Photos(station.Slug);
        Assert.Equal([prices], after.Photos.Select(p => p.Id));
        Assert.Equal(entrance, after.Hero?.Id);
    }

    [SqlFact]
    public async Task Ein_Vorschlag_verwendet_nur_Fotos_dieser_Station_und_nur_passende_Abschnitte()
    {
        // Arrange
        var (admin, anna) = await Prepare();
        var station = await Station(SevenOceans);
        var other = await Read(d => d.FillingStations.AsNoTracking().FirstAsync(s => s.Id != station.Id));
        var foreign = (await Upload(anna, other.Id, MediaSection.Station)).MediaId!.Value;
        var ofAdmin = (await Upload(admin, station.Id, MediaSection.Station)).MediaId!.Value;
        var own = (await Upload(anna, station.Id, MediaSection.Station)).MediaId!.Value;

        // Act
        var results = new List<EditorialResult>();
        foreach (var use in new MediaUse[] { new(foreign, MediaSection.Station), new(ofAdmin, MediaSection.Station), new(own, MediaSection.Underwater) })
        {
            results.Add(await Propose(anna, station.Id, ContentOf(station) with { Media = [use] }));
        }

        var upload = await Upload(anna, station.Id, MediaSection.Underwater);

        // Assert
        Assert.All(results, r => Assert.Equal([EditorialError.InvalidMedia], r.Errors));
        Assert.False(upload.Succeeded);
    }

    [SqlFact]
    public async Task Ein_Foto_in_einem_offenen_Vorschlag_bleibt_beim_Aufraeumen_und_ein_geloeschtes_verschwindet_auch_als_Titelbild()
    {
        // Arrange
        var (admin, anna) = await Prepare();
        var station = await Station(SevenOceans);
        var proposed = (await Upload(anna, station.Id, MediaSection.Station)).MediaId!.Value;
        await Upload(anna, station.Id, MediaSection.Station);
        await Propose(anna, station.Id, ContentOf(station) with { Media = [new(proposed, MediaSection.Station)], HeroMediaId = proposed });
        Sql.Time.Now = Sql.Time.Now.AddDays(31);

        // Act
        var purged = await Command<PurgeUnusedMediaCommand, PurgeUnusedMediaResult>(new PurgeUnusedMediaCommand());
        await Command<ApproveRevisionCommand, EditorialResult>(new ApproveRevisionCommand(admin, (await Latest(station.Id)).Id));
        var published = await Photos(station.Slug);
        await Command<DeleteMediaCommand, UploadMediaResult>(new DeleteMediaCommand(admin, proposed));

        // Assert
        Assert.Equal(1, purged.Deleted);
        Assert.Equal(proposed, published.Hero?.Id);
        Assert.Null((await Photos(station.Slug)).Hero);
        Assert.Null((await Station(SevenOceans)).HeroMediaId);
    }

    private async Task<(string Admin, string Anna)> Prepare()
    {
        await Command<SeedWaterBodiesCommand, SeedWaterBodiesResult>(new SeedWaterBodiesCommand());
        var admin = await Admin();
        var anna = await RegisterConfirmed("anna@example.org", "Anna");
        await Import();
        Sql.Mail.Sent.Clear();
        return (admin, anna);
    }

    private async Task<string> Admin() =>
        (await Command<EnsureAdminsCommand, EnsureAdminsResult>(new EnsureAdminsCommand([new AdminAccount("admin@example.org", "Admin")]))).UserIds[0];

    private Task<ImportSusvFillingStationsResult> Import() =>
        Command<ImportSusvFillingStationsCommand, ImportSusvFillingStationsResult>(new ImportSusvFillingStationsCommand(Force: true));

    private Task<BackfillFillingStationRevisionsResult> Backfill() =>
        Command<BackfillFillingStationRevisionsCommand, BackfillFillingStationRevisionsResult>(new BackfillFillingStationRevisionsCommand());

    private async Task<EditorialResult> Propose(string editor, Guid stationId, FillingStationContent content, bool confirmsContact = true) =>
        await Command<ProposeFillingStationChangeCommand, EditorialResult>(
            new ProposeFillingStationChangeCommand(editor, stationId, (await Revisions(stationId)).Last(r => r.Status == RevisionStatus.Approved).Number, content, null, ConfirmsContact: confirmsContact), CancellationToken.None);

    private Task<EditorialResult> Archive(string editor, Guid stationId, bool archived) =>
        Command<ArchiveFillingStationCommand, EditorialResult>(new ArchiveFillingStationCommand(editor, stationId, archived));

    private async Task ProposeSite(string admin, string editor)
    {
        await AddRiffWilliams(admin);
        var waterBody = await Read(d => d.WaterBodies.Select(w => w.Id).FirstAsync());
        await Command<ProposeDiveSiteCommand, EditorialResult>(new ProposeDiveSiteCommand(editor, "Neuer Platz", waterBody, 47.28, 8.6, null, null, null));
    }

    private Task<UploadMediaResult> Upload(string uploader, Guid stationId, MediaSection section) =>
        Command<UploadMediaCommand, UploadMediaResult>(new UploadMediaCommand(
            uploader, stationId, TestImages.Jpeg(), "image/jpeg", "Anna Muster", null, section, null, true, [], RevisionSubject.FillingStation));

    private Task<StationPhotos> Photos(string slug) => Query<GetStationPhotosQuery, StationPhotos>(new GetStationPhotosQuery(slug, "de"));

    private Task<FillingStationDetail?> Public(string slug) => Query<GetFillingStationQuery, FillingStationDetail?>(new GetFillingStationQuery(slug, "de"));

    private Task<FillingStation> Station(int susvId) =>
        Read(d => d.FillingStations.AsNoTracking().Include(s => s.Gases).Include(s => s.Translations).SingleAsync(s => s.SusvId == susvId));

    private Task<List<FillingStationRevision>> Revisions(Guid stationId) =>
        Read(d => d.FillingStationRevisions.AsNoTracking().Where(r => r.FillingStationId == stationId).OrderBy(r => r.Number).ToListAsync());

    private async Task<FillingStationRevision> Latest(Guid stationId) => (await Revisions(stationId))[^1];

    private static FillingStationContent ContentOf(FillingStation station) => new(
        station.Name, station.Operator, station.HasOutdoorFilling, station.Access, station.MembershipUrl, station.Location.Y, station.Location.X,
        station.PostalCode, station.Locality, station.WebsiteUrl, station.PriceListUrl, station.Phone,
        [.. station.Gases.Select(g => new StationGasContent(g.Gas, []))], [], station.SusvAttributionRemoved);

    private async Task<T> Read<T>(Func<TauchplaetzeDbContext, Task<T>> read)
    {
        await using var scope = Sql.Services.CreateAsyncScope();
        return await read(scope.ServiceProvider.GetRequiredService<TauchplaetzeDbContext>());
    }

    private string SusvMap() => Sql.Sources.SusvMaps.TryGetValue("fillingstation-de", out var map) ? map : TestData.Read("susv", "map-fillingstation-de.json");

    private void SusvSends(string before, string after) => Sql.Sources.SusvMaps["fillingstation-de"] = SusvMap().Replace(before, after, StringComparison.Ordinal);

    private void SusvAdds(params (int Id, string Title)[] added)
    {
        var node = JsonNode.Parse(TestData.Read("susv", "map-fillingstation-de.json"))!;
        var entries = node["content"]!["entries"]!.AsArray();
        foreach (var (id, title) in added)
        {
            var copy = entries[0]!.DeepClone();
            copy["id"] = id;
            copy["title"] = title;
            copy["detailUrl"] = $"https://susv.ch/de/neu-{id}/";
            entries.Add(copy);
        }

        Sql.Sources.SusvMaps["fillingstation-de"] = node.ToJsonString();
    }
}
