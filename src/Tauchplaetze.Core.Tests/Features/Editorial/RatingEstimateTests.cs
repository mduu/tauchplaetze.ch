using Tauchplaetze.Core.Features.Editorial;
using Tauchplaetze.Core.Features.Terrain;
using Tauchplaetze.Core.Features.WaterBodies;

namespace Tauchplaetze.Core.Tests.Features.Editorial;

public class RatingEstimateTests
{
    [Theory]
    [InlineData(10, 0.30, 4, RatingReason.DeepAtShore, 4)]
    [InlineData(25, 0.02, 3, RatingReason.DeepNearShore, 3)]
    [InlineData(80, 0.06, 3, RatingReason.SteepSlopes, 4)]
    [InlineData(80, 0.005, 2, RatingReason.GentleSlope, 2)]
    public void Am_See_folgen_Schwierigkeit_und_Wand_aus_dem_Seegrund(int distanceTo30, double steepShare, int difficulty, RatingReason reason, int wall)
    {
        // Arrange
        var input = new RatingInput(WaterBodyType.Lake, 406, new TerrainShape(distanceTo30, steepShare), []);

        // Act
        var suggestions = RatingEstimate.For(input);

        // Assert
        Assert.Equal((RatingField.Difficulty, (byte)difficulty, reason), suggestions.Where(s => s.Field == RatingField.Difficulty).Select(s => (s.Field, s.Value, s.Reason)).Single());
        Assert.Equal((byte)wall, suggestions.Single(s => s.Field == RatingField.Wall).Value);
        Assert.Equal((byte)1, suggestions.Single(s => s.Field == RatingField.Current).Value);
    }

    [Fact]
    public void Ein_Fluss_ist_anspruchsvoll_mit_starker_Stroemung()
    {
        // Act
        var suggestions = RatingEstimate.For(new RatingInput(WaterBodyType.River, 340, null, []));

        // Assert
        Assert.Equal(
            [(RatingField.Difficulty, (byte)4, RatingReason.River), (RatingField.Current, (byte)4, RatingReason.River)],
            suggestions.Select(s => (s.Field, s.Value, s.Reason)));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Ein_See_ab_1000_m_ist_mindestens_mittel_auch_ohne_Raster(bool withShape)
    {
        // Arrange
        var shape = withShape ? new TerrainShape(null, 0) : null;

        // Act
        var suggestion = RatingEstimate.For(new RatingInput(WaterBodyType.Lake, 1797, shape, [])).Single(s => s.Field == RatingField.Difficulty);

        // Assert
        Assert.Equal(((byte)3, RatingReason.Altitude), (suggestion.Value, suggestion.Reason));
    }

    [Fact]
    public void Ohne_Raster_unter_1000_m_gibt_es_keine_Schwierigkeit()
    {
        // Act
        var suggestions = RatingEstimate.For(new RatingInput(WaterBodyType.Lake, 600, null, []));

        // Assert
        Assert.DoesNotContain(suggestions, s => s.Field is RatingField.Difficulty or RatingField.Wall);
    }

    [Fact]
    public void Wrack_und_Hoehle_im_Text_sind_Vorschlaege_ohne_Vorauswahl()
    {
        // Act
        var suggestions = RatingEstimate.For(new RatingInput(WaterBodyType.Lake, 406, null, ["Grottoni", "Ein Wrack auf 30 m"]));

        // Assert
        Assert.Equal(
            [(RatingField.Wrecks, false), (RatingField.Cave, false)],
            suggestions.Where(s => s.Field is RatingField.Wrecks or RatingField.Cave).Select(s => (s.Field, s.Recommended)));
    }

    [Fact]
    public void Ein_Eintrag_aus_dem_Wissen_ersetzt_den_Vorschlag_der_Regel_fuer_dasselbe_Feld()
    {
        // Arrange
        var rule = RatingEstimate.For(new RatingInput(WaterBodyType.Lake, 395, new TerrainShape(80, 0), []));

        // Act
        var suggestions = RatingKnowledge.Apply("die-jura-wrack-bottighofen", rule);

        // Assert
        Assert.Equal(
            [(RatingField.Difficulty, (byte)4, RatingReason.Knowledge), (RatingField.Wall, (byte)2, RatingReason.GentleSlope), (RatingField.Current, (byte)1, RatingReason.Lake), (RatingField.Wrecks, (byte)5, RatingReason.Knowledge)],
            suggestions.Select(s => (s.Field, s.Value, s.Reason)));
        Assert.All(suggestions.Where(s => s.Reason == RatingReason.Knowledge), s => Assert.False(string.IsNullOrWhiteSpace(s.Note)));
    }
}
