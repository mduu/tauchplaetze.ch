using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace Tauchplaetze.Core.Features.Terrain;

/// <summary>Name einer Datei: Ecke in LV95 und Hash des Inhalts. Ein neues Raster bekommt einen neuen Namen, darum darf der Browser die Datei lange behalten.</summary>
internal static partial class TerrainFiles
{
    public static string Name(int east, int north, byte[] content) =>
        $"{east}_{north}-{Convert.ToHexStringLower(SHA256.HashData(content))[..10]}.bin";

    public static bool IsValidName(string file) => NamePattern().IsMatch(file);

    [GeneratedRegex("^[0-9]{7}_[0-9]{7}-[0-9a-f]{10}\\.bin$")]
    private static partial Regex NamePattern();
}
