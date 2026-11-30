namespace Tauchplaetze.Core.CrossCutting.Geo;

/// <summary>Umrechnung zwischen WGS84 und LV95 mit den Näherungsformeln von swisstopo (Genauigkeit rund 1 m).</summary>
internal static class Lv95
{
    public static (double East, double North) FromWgs84(double latitude, double longitude)
    {
        var phi = (latitude * 3600 - 169028.66) / 10000;
        var lambda = (longitude * 3600 - 26782.5) / 10000;
        var east = 2600072.37 + 211455.93 * lambda - 10938.51 * lambda * phi - 0.36 * lambda * phi * phi - 44.54 * lambda * lambda * lambda;
        var north = 1200147.07 + 308807.95 * phi + 3745.25 * lambda * lambda + 76.63 * phi * phi - 194.56 * lambda * lambda * phi + 119.79 * phi * phi * phi;
        return (east, north);
    }

    public static (double Latitude, double Longitude) ToWgs84(double east, double north)
    {
        var y = (east - 2_600_000) / 1_000_000;
        var x = (north - 1_200_000) / 1_000_000;
        var lambda = 2.6779094 + 4.728982 * y + 0.791484 * y * x + 0.1306 * y * x * x - 0.0436 * y * y * y;
        var phi = 16.9023892 + 3.238272 * x - 0.270978 * y * y - 0.002528 * x * x - 0.0447 * y * y * x - 0.0140 * x * x * x;
        return (phi * 100 / 36, lambda * 100 / 36);
    }
}
