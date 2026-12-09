namespace Tauchplaetze.Web.Features.Platform;

/// <summary>Runde Schritte für die senkrechte Achse eines Diagramms: 1, 2, 2.5 oder 5 mal eine Zehnerpotenz, etwa vier Schritte bis über das Maximum.</summary>
internal static class AxisSteps
{
    private const int Target = 4;

    private static readonly double[] Nice = [1, 2, 2.5, 5, 10];

    /// <summary>Die Werte der Linien von 0 bis zum ersten Schritt, der <paramref name="max"/> erreicht. <paramref name="whole"/>: nur ganze Zahlen.</summary>
    public static IReadOnlyList<double> For(double max, bool whole)
    {
        var raw = max / Target;
        var magnitude = Math.Pow(10, Math.Floor(Math.Log10(raw)));
        var step = Nice.Select(n => n * magnitude).First(s => s >= raw * 0.999);
        if (whole)
        {
            step = Math.Max(1, Math.Ceiling(step));
        }

        var count = (int)Math.Ceiling(max / step - 1e-9);
        return [.. Enumerable.Range(0, count + 1).Select(i => Math.Round(i * step, 10))];
    }
}
