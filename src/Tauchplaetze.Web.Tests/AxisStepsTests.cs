using Tauchplaetze.Web.Features.Platform;

namespace Tauchplaetze.Web.Tests;

/// <remarks>Story 012: Die senkrechte Achse zeigt runde Zwischenschritte bis über das Maximum.</remarks>
public class AxisStepsTests
{
    [Theory]
    [InlineData(8, true, new[] { 0d, 2, 4, 6, 8 })]
    [InlineData(53, true, new[] { 0d, 20, 40, 60 })]
    [InlineData(3, true, new[] { 0d, 1, 2, 3 })]
    [InlineData(1, true, new[] { 0d, 1 })]
    [InlineData(10, true, new[] { 0d, 5, 10 })]
    [InlineData(100, true, new[] { 0d, 25, 50, 75, 100 })]
    [InlineData(0.05, false, new[] { 0d, 0.02, 0.04, 0.06 })]
    [InlineData(1, false, new[] { 0d, 0.25, 0.5, 0.75, 1 })]
    public void Die_Schritte_sind_rund_reichen_bis_ueber_das_Maximum_und_bei_Zaehlern_ganz(double max, bool whole, double[] expected)
    {
        // Act
        var steps = AxisSteps.For(max, whole);

        // Assert
        Assert.Equal(expected, steps);
    }
}
