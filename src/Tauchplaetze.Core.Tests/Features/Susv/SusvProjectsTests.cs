using Tauchplaetze.Core.CrossCutting.Geo;
using Tauchplaetze.Core.Data;
using Tauchplaetze.Core.Data.Entities;
using Tauchplaetze.Core.Features.Accounts.Commands;
using Tauchplaetze.Core.Features.DiveSites;
using Tauchplaetze.Core.Features.DiveSites.Queries;
using Tauchplaetze.Core.Features.Susv;
using Tauchplaetze.Core.Features.Susv.Commands;
using Tauchplaetze.Core.Features.WaterBodies.Commands;
using Tauchplaetze.Core.Tests.Sql;

namespace Tauchplaetze.Core.Tests.Features.Susv;

/// <remarks>Story 004. Die Einträge entstehen direkt in der Datenbank, mit Link pro Sprache.</remarks>
public class SusvProjectsTests(SqlServer sql) : SqlTest(sql)
{
    [SqlFact]
    public async Task Die_Platzseite_zeigt_nur_bestaetigte_nicht_entfernte_Projekte_mit_Link_in_der_Sprache_ohne_die_Ausbaustufe_zu_aendern()
    {
        // Arrange
        var site = await Prepare();
        await Sql.Arrange(db =>
        {
            Add(db, site, 1, SusvTopic.Defibrillator, SusvReviewStatus.Confirmed);
            Add(db, site, 2, SusvTopic.MobileToilet, SusvReviewStatus.Pending);
            Add(db, site, 3, SusvTopic.InclusiveSite, SusvReviewStatus.Confirmed);
            Add(db, site, 4, SusvTopic.SupportProject, SusvReviewStatus.Confirmed, removed: true);
            return Task.CompletedTask;
        });

        // Act
        var details = ((DiveSiteLookup.Found)await Query<GetDiveSiteQuery, DiveSiteLookup>(new GetDiveSiteQuery("riff-williams-herrliberg", "fr"))).Site;

        // Assert
        Assert.Equal([SusvTopic.Defibrillator, SusvTopic.InclusiveSite], details.SusvProjectList.Select(p => p.Topic));
        Assert.Equal("https://susv.ch/fr/1/", details.SusvProject(SusvTopic.Defibrillator)!.DetailUrl);
        Assert.Equal((0, true), (details.ContentLevel, details.IsDirectoryOnly));
    }

    [SqlFact]
    public async Task Der_Filter_Inklusion_findet_nur_Plaetze_mit_bestaetigtem_Inklusions_Tauchplatz()
    {
        // Arrange
        var site = await Prepare();
        var entry = Guid.Empty;
        await Sql.Arrange(db =>
        {
            entry = Add(db, site, 3, SusvTopic.InclusiveSite, SusvReviewStatus.Pending);
            return Task.CompletedTask;
        });
        var pending = await Query<FindDiveSitesQuery, FoundDiveSites>(new FindDiveSitesQuery("de", Traits: [SiteTrait.Inclusive]));
        await Command<ReviewSusvEntryCommand, ReviewSusvEntryResult>(new ReviewSusvEntryCommand(await Admin(), entry, SusvReviewAction.Confirm, [site]));

        // Act
        var confirmed = await Query<FindDiveSitesQuery, FoundDiveSites>(new FindDiveSitesQuery("de", Traits: [SiteTrait.Inclusive]));

        // Assert
        Assert.Empty(pending.Sites);
        var found = Assert.Single(confirmed.Sites);
        Assert.Contains(SiteTrait.Inclusive, found.Traits);
    }

    [SqlFact]
    public async Task Die_Listen_zeigen_Symbole_nur_fuer_bestaetigte_Projekte_und_Orte_an_Land()
    {
        // Arrange
        var site = await Prepare();
        await Sql.Arrange(db =>
        {
            Add(db, site, 1, SusvTopic.Defibrillator, SusvReviewStatus.Confirmed);
            Add(db, site, 2, SusvTopic.MobileToilet, SusvReviewStatus.Pending);
            db.DiveSiteEntryPoints.Add(new DiveSiteEntryPoint { Id = Guid.CreateVersion7(), DiveSiteId = site, Kind = EntryPointKind.Parking, Location = GeoPoints.Create(47.285, 8.609) });
            db.DiveSiteEntryPoints.Add(new DiveSiteEntryPoint { Id = Guid.CreateVersion7(), DiveSiteId = site, Kind = EntryPointKind.EntryAndExit, Location = GeoPoints.Create(47.285, 8.608), SortOrder = 1 });
            return Task.CompletedTask;
        });

        // Act
        var list = await Query<GetDiveSitesQuery, IReadOnlyList<DiveSiteListItem>>(new GetDiveSitesQuery("de"));
        var found = await Query<FindDiveSitesQuery, FoundDiveSites>(new FindDiveSitesQuery("de"));

        // Assert
        Assert.Equal([SiteSymbol.Defibrillator, SiteSymbol.Parking], Assert.Single(list).SymbolList.Items);
        Assert.Equal([SiteSymbol.Defibrillator, SiteSymbol.Parking], Assert.Single(found.Sites).SymbolList.Items);
    }

    [SqlFact]
    public async Task Platzseite_in_zwei_Sprachen_und_Liste_lesen_die_Eintraege_des_SUSV_nur_beim_ersten_Mal_aus_der_Datenbank()
    {
        // Arrange
        var site = await Prepare();
        await Sql.Arrange(db =>
        {
            Add(db, site, 1, SusvTopic.Defibrillator, SusvReviewStatus.Confirmed);
            return Task.CompletedTask;
        });
        Sql.Queries.Clear();
        await Query<GetDiveSiteQuery, DiveSiteLookup>(new GetDiveSiteQuery("riff-williams-herrliberg", "de"));
        var first = Sql.Queries.From("SusvEntries");

        // Act
        var french = ((DiveSiteLookup.Found)await Query<GetDiveSiteQuery, DiveSiteLookup>(new GetDiveSiteQuery("riff-williams-herrliberg", "fr"))).Site;
        var list = await Query<GetDiveSitesQuery, IReadOnlyList<DiveSiteListItem>>(new GetDiveSitesQuery("it"));

        // Assert
        Assert.True(first > 0);
        Assert.Equal(first, Sql.Queries.From("SusvEntries"));
        Assert.Equal("https://susv.ch/fr/1/", french.SusvProject(SusvTopic.Defibrillator)!.DetailUrl);
        Assert.Contains(SiteSymbol.Defibrillator, Assert.Single(list).SymbolList.Items);
    }

    private async Task<Guid> Prepare()
    {
        await Command<SeedWaterBodiesCommand, SeedWaterBodiesResult>(new SeedWaterBodiesCommand());
        return await AddRiffWilliams(await Admin());
    }

    private async Task<string> Admin() =>
        (await Command<EnsureAdminsCommand, EnsureAdminsResult>(new EnsureAdminsCommand([new AdminAccount("admin@example.org", "Admin")]))).UserIds[0];

    private static Guid Add(TauchplaetzeDbContext db, Guid site, int sourceId, SusvTopic topic, SusvReviewStatus status, bool removed = false)
    {
        var id = Guid.CreateVersion7();
        db.SusvEntries.Add(new SusvEntry
        {
            Id = id,
            SourceId = sourceId,
            Topic = topic,
            Location = GeoPoints.Create(47.2849, 8.6085),
            ContentHash = "x",
            ReviewStatus = status,
            RemovedAt = removed ? DateTimeOffset.UtcNow : null,
            Translations =
            [
                new() { Culture = "de", Title = "Eintrag", DetailUrl = $"https://susv.ch/de/{sourceId}/" },
                new() { Culture = "fr", Title = "Entrée", DetailUrl = $"https://susv.ch/fr/{sourceId}/" },
            ],
            Sites = [new() { EntryId = id, DiveSiteId = site }],
        });
        return id;
    }
}
