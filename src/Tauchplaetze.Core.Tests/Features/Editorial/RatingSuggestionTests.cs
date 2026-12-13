using Tauchplaetze.Core.Data.Entities;
using Tauchplaetze.Core.Features.Accounts.Commands;
using Tauchplaetze.Core.Features.Editorial;
using Tauchplaetze.Core.Features.Editorial.Commands;
using Tauchplaetze.Core.Features.Editorial.Queries;
using Tauchplaetze.Core.Features.Media;
using Tauchplaetze.Core.Features.Media.Commands;
using Tauchplaetze.Core.Features.Terrain;
using Tauchplaetze.Core.Features.WaterBodies.Commands;
using Tauchplaetze.Core.Tests.Features.Media;
using Tauchplaetze.Core.Tests.Features.Terrain;
using Tauchplaetze.Core.Tests.Sql;

namespace Tauchplaetze.Core.Tests.Features.Editorial;

/// <remarks>Story 015. Riff Williams liegt an einer Wand: 30 m Tiefe nach 15 m.</remarks>
public class RatingSuggestionTests(SqlServer sql) : SqlTest(sql)
{
    [SqlFact]
    public async Task Die_Erstbewertung_schlaegt_nur_fehlende_Bewertungen_vor_und_uebernimmt_sie_als_freigegebene_Version_mit_den_Fotos()
    {
        // Arrange
        var (admin, site) = await Prepare();
        var photo = (await Command<UploadMediaCommand, UploadMediaResult>(new UploadMediaCommand(
            admin, site, TestImages.Jpeg(), "image/jpeg", "Anna Muster", null, MediaSection.Underwater, 18, true, [new MediaText("de", "Hecht", "Hecht an der Wand")]))).MediaId!.Value;
        var edit = await ForEditing(site);
        await Command<ProposeChangeCommand, EditorialResult>(new ProposeChangeCommand(admin, site, edit.BaseNumber, edit.Content with
        {
            WallRating = 2,
            Media = [new MediaUse(photo, MediaSection.Underwater)],
        }, null));

        // Act
        var suggestions = Assert.Single(await Suggestions()).Suggestions;
        var result = await Command<ApplyRatingSuggestionsCommand, ApplyRatingSuggestionsResult>(
            new ApplyRatingSuggestionsCommand(admin, [new RatingChoice(site, 3, 4, 1, null, false)]));

        // Assert
        Assert.Equal(
            [(RatingField.Difficulty, (byte)3, RatingReason.DeepNearShore), (RatingField.Current, (byte)1, RatingReason.Lake)],
            suggestions.Select(s => (s.Field, s.Value, s.Reason)));
        Assert.Equal(new ApplyRatingSuggestionsResult(true, 1), result);
        var after = await ForEditing(site);
        Assert.Equal(((byte?)3, (byte?)2, (byte?)1, (byte?)null), (after.Content.DifficultyRating, after.Content.WallRating, after.Content.CurrentRating, after.Content.WrecksRating));
        Assert.Equal(edit.BaseNumber + 2, after.BaseNumber);
        Assert.Equal([photo], after.Content.MediaList.Select(m => m.MediaId));
        Assert.Contains(Sql.Media.Public.Keys, k => k.StartsWith(photo.ToString(), StringComparison.Ordinal));
        Assert.Empty(await Suggestions());
    }

    [SqlFact]
    public async Task Ohne_Moderation_aendert_die_Erstbewertung_nichts_und_ein_zweites_Uebernehmen_auch_nicht()
    {
        // Arrange
        var (admin, site) = await Prepare();
        var anna = await RegisterConfirmed("anna@example.org", "Anna");
        RatingChoice[] choices = [new RatingChoice(site, 3, 4, 1, null, false)];

        // Act
        var byAnna = await Command<ApplyRatingSuggestionsCommand, ApplyRatingSuggestionsResult>(new ApplyRatingSuggestionsCommand(anna, choices));
        var first = await Command<ApplyRatingSuggestionsCommand, ApplyRatingSuggestionsResult>(new ApplyRatingSuggestionsCommand(admin, choices));
        var second = await Command<ApplyRatingSuggestionsCommand, ApplyRatingSuggestionsResult>(new ApplyRatingSuggestionsCommand(admin, choices));

        // Assert
        Assert.Equal(new ApplyRatingSuggestionsResult(false, 0), byAnna);
        Assert.Equal(new ApplyRatingSuggestionsResult(true, 1), first);
        Assert.Equal(new ApplyRatingSuggestionsResult(true, 0), second);
    }

    private Task<IReadOnlyList<SiteRatingSuggestions>> Suggestions() =>
        Query<GetRatingSuggestionsQuery, IReadOnlyList<SiteRatingSuggestions>>(new GetRatingSuggestionsQuery("de"));

    private async Task<DiveSiteForEditing> ForEditing(Guid site) =>
        (await Query<GetDiveSiteForEditingQuery, DiveSiteForEditing?>(new GetDiveSiteForEditingQuery(site)))!;

    private async Task<(string Admin, Guid Site)> Prepare()
    {
        await Command<SeedWaterBodiesCommand, SeedWaterBodiesResult>(new SeedWaterBodiesCommand());
        var admin = (await Command<EnsureAdminsCommand, EnsureAdminsResult>(new EnsureAdminsCommand([new AdminAccount("admin@example.org", "Admin")]))).UserIds[0];
        var site = await AddRiffWilliams(admin);
        const string file = "2687000_1239000-0123456789.bin";
        Sql.TerrainFiles.Files[file] = TerrainShapeTests.Slope(distanceTo30: 15);
        await Sql.Arrange(db =>
        {
            db.SiteTerrains.Add(new SiteTerrain { DiveSiteId = site, Status = TerrainStatus.Ready, File = file, Lake = "zuerichsee", Version = TerrainRules.Version });
            return db.SaveChangesAsync();
        });
        return (admin, site);
    }
}
