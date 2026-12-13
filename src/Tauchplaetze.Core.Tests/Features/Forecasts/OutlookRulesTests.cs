using Tauchplaetze.Core.Features.Forecasts.Calculation;
using Tauchplaetze.Core.Features.Forecasts.Queries;

namespace Tauchplaetze.Core.Tests.Features.Forecasts;

public class OutlookRulesTests
{
    private static readonly DateOnly Today = new(2026, 10, 17);

    [Theory]
    [InlineData(5.0, 5.5, OutlookTrend.Better)]
    [InlineData(5.0, 5.4, OutlookTrend.Same)]
    [InlineData(5.0, 4.6, OutlookTrend.Same)]
    [InlineData(5.0, 4.5, OutlookTrend.Worse)]
    public void Ab_einer_Aenderung_von_einem_halben_Punkt_bis_zum_letzten_Tag_gilt_es_als_besser_oder_schlechter(double first, double last, OutlookTrend expected)
    {
        // Arrange
        OutlookDay[] days = [new(Today, (decimal)first, 3), new(Today.AddDays(1), 9.9m, 3), new(Today.AddDays(3), (decimal)last, 3)];

        // Act
        var trend = OutlookRules.Trend(days);

        // Assert
        Assert.Equal(expected, trend);
    }

    [Fact]
    public void Mit_nur_einem_Tag_gibt_es_keine_Tendenz()
    {
        // Act
        var trend = OutlookRules.Trend([new OutlookDay(Today, 5.0m, 2)]);

        // Assert
        Assert.Null(trend);
    }
}
