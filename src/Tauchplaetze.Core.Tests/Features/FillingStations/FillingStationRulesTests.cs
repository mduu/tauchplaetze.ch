using Tauchplaetze.Core.Features.FillingStations;

namespace Tauchplaetze.Core.Tests.Features.FillingStations;

public class FillingStationRulesTests
{
    [Theory]
    [InlineData("044 123 45 67", "0441234567")]
    [InlineData("+41 (0)44 123-45-67", "+41441234567")]
    [InlineData("044 / 123.45.67", "0441234567")]
    [InlineData("044 123 45 67 (abends)", null)]
    [InlineData("Telefon neu", null)]
    public void Nur_eine_waehlbare_Nummer_ergibt_einen_Link(string phone, string? link)
    {
        // Act
        var dial = FillingStationRules.PhoneLinkOf(phone);

        // Assert
        Assert.Equal(link, dial);
    }

    [Theory]
    [InlineData("2026-12-14", "2026-12-21", true)]
    [InlineData("2026-12-21", "2026-12-22", false)]
    [InlineData("2026-12-20", "2026-12-23", true)]
    [InlineData("2026-12-21", "2026-12-27", false)]
    public void Der_Abgleich_ist_faellig_ohne_Erfolg_seit_dem_letzten_Montag(string lastSync, string today, bool due)
    {
        // Act
        var result = FillingStationRules.IsSyncDue(DateOnly.Parse(lastSync), DateOnly.Parse(today));

        // Assert
        Assert.Equal(due, result);
    }

    [Theory]
    [InlineData("Füllstation Zürich", 1, "fuellstation-zuerich")]
    [InlineData("★★★", 42, "station-42")]
    public void Der_Slug_kommt_aus_dem_Titel_sonst_aus_der_Nummer(string title, int susvId, string slug)
    {
        // Act
        var result = FillingStationRules.SlugOf(title, susvId);

        // Assert
        Assert.Equal(slug, result);
    }

    [Fact]
    public void Ein_langer_Titel_ergibt_einen_Slug_mit_Platz_fuer_eine_Nummer()
    {
        // Arrange
        var title = string.Join(' ', Enumerable.Repeat("Tauchsportzentrum", 15));

        // Act
        var slug = FillingStationRules.SlugOf(title, 1);

        // Assert
        Assert.InRange(slug.Length, 1, FillingStationRules.NameLength - 10);
        Assert.False(slug.EndsWith('-'));
    }

    [Theory]
    [InlineData("Gefüllt werden kann rund um die Uhr. Verfügbar si …", "Gefüllt werden kann rund um die Uhr.")]
    [InlineData("Füllt während der Öffnungszeiten, 200 Bar, Luft, EAN Nitrox Zur Website", "Füllt während der Öffnungszeiten, 200 Bar, Luft, EAN Nitrox")]
    [InlineData("Remplissage pendant les heures d’ouverture, 200 bars, air comprimé. Accéder au site web", "Remplissage pendant les heures d’ouverture, 200 bars, air comprimé.")]
    [InlineData("Ricarica durante gli orari di apertura, 200 bar, aria compressa. Vai al sito web", "Ricarica durante gli orari di apertura, 200 bar, aria compressa.")]
    [InlineData("Ohne Satzende gekürzt …", "Ohne Satzende gekürzt …")]
    [InlineData("Ein ganzer Text.", "Ein ganzer Text.")]
    [InlineData("…", null)]
    public void Ein_gekuerzter_Text_des_SUSV_endet_am_letzten_ganzen_Satz(string text, string? readable)
    {
        // Act
        var result = FillingStationRules.ReadableSusvText(text);

        // Assert
        Assert.Equal(readable, result);
    }
}
