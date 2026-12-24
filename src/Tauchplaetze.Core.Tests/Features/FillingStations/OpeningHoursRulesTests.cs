using Tauchplaetze.Core.Features.FillingStations;

namespace Tauchplaetze.Core.Tests.Features.FillingStations;

public class OpeningHoursRulesTests
{
    private static readonly DateOnly Thursday = new(2026, 12, 24);

    private static readonly OpeningHours Weekdays = new(
        false,
        [new(DayOfWeek.Thursday, [Window("13:30", "18:30"), Window("09:00", "12:00")]), new(DayOfWeek.Saturday, [Window("09:00", "00:00")])],
        [new(new(2026, 12, 25), new(2026, 12, 27), []), new(new(2026, 12, 28), new(2026, 12, 28), [Window("10:00", "11:00")])]);

    [Fact]
    public void Eine_Ausnahme_ersetzt_den_Wochenplan_an_jedem_ihrer_Tage()
    {
        // Act
        var days = OpeningHoursRules.Upcoming(OpeningHoursRules.Normalize(Weekdays), Thursday);

        // Assert
        Assert.Equal(Enumerable.Range(0, 8).Select(Thursday.AddDays), days.Select(d => d.Date));
        Assert.Equal([Window("09:00", "12:00"), Window("13:30", "18:30")], days[0].Windows);
        Assert.All(days.Skip(1).Take(3), d => Assert.Empty(d.Windows));
        Assert.Equal([Window("10:00", "11:00")], days[4].Windows);
        Assert.Empty(days[5].Windows);
        Assert.Equal(2, days[7].Windows.Count);
    }

    [Fact]
    public void Rund_um_die_Uhr_ist_jeder_Tag_offen_ausser_an_Ausnahmen()
    {
        // Act
        var days = OpeningHoursRules.Upcoming(new OpeningHours(true, [], [new(Thursday, Thursday, [])]), Thursday);

        // Assert
        Assert.Empty(days[0].Windows);
        Assert.All(days.Skip(1), d => Assert.Equal([Window("00:00", "00:00")], d.Windows));
    }

    [Fact]
    public void Ohne_Wochenplan_ist_nicht_bekannt_ob_offen_ist()
    {
        // Act & Assert
        Assert.Empty(OpeningHoursRules.Upcoming(null, Thursday));
        Assert.Empty(OpeningHoursRules.Upcoming(new OpeningHours(false, [], [new(Thursday, Thursday, [])]), Thursday));
    }

    [Theory]
    [InlineData("09:00", "12:00", "12:00", "14:00", true)]
    [InlineData("09:00", "12:00", "18:00", "00:00", true)]
    [InlineData("09:00", "12:00", "11:00", "14:00", false)]
    [InlineData("09:00", "09:00", "11:00", "14:00", false)]
    [InlineData("12:00", "09:00", "13:00", "14:00", false)]
    [InlineData("09:00", "00:00", "13:00", "14:00", false)]
    public void Zeitfenster_enden_nach_dem_Beginn_und_ueberschneiden_sich_nicht(string from1, string to1, string from2, string to2, bool valid)
    {
        // Arrange
        var hours = new OpeningHours(false, [new(DayOfWeek.Monday, [Window(from2, to2), Window(from1, to1)])], []);

        // Act & Assert
        Assert.Equal(valid, OpeningHoursRules.IsValid(hours));
    }

    [Theory]
    [InlineData(1, 5, 6, 9, true)]
    [InlineData(1, 5, 5, 9, false)]
    [InlineData(5, 1, 6, 9, false)]
    public void Ausnahmen_ueberschneiden_sich_nicht_und_enden_nicht_vor_dem_Beginn(int from1, int until1, int from2, int until2, bool valid)
    {
        // Arrange
        var hours = new OpeningHours(true, [], [new(new(2027, 1, from2), new(2027, 1, until2), []), new(new(2027, 1, from1), new(2027, 1, until1), [])]);

        // Act & Assert
        Assert.Equal(valid, OpeningHoursRules.IsValid(hours));
    }

    private static TimeWindow Window(string from, string to) => new(TimeOnly.Parse(from, System.Globalization.CultureInfo.InvariantCulture), TimeOnly.Parse(to, System.Globalization.CultureInfo.InvariantCulture));
}
