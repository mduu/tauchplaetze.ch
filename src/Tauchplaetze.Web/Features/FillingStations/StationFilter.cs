using Microsoft.AspNetCore.WebUtilities;
using Tauchplaetze.Core.Features.FillingStations;
using Tauchplaetze.Core.Features.WaterBodies;

namespace Tauchplaetze.Web.Features.FillingStations;

/// <summary>Filter der Seite «Füllstationen» aus der URL. Unbekannte Werte fallen weg (Story 016, Akzeptanzkriterium 2).</summary>
internal sealed record StationFilter(
    SwissRegion? Region,
    IReadOnlySet<FillingGas> Gases,
    IReadOnlySet<FillingStationAccess> Accesses,
    IReadOnlySet<FillingStationOperator> Operators,
    bool OutdoorOnly)
{
    public static readonly IReadOnlyDictionary<FillingStationAccess, string> AccessKeys = new Dictionary<FillingStationAccess, string>
    {
        [FillingStationAccess.Public] = "public",
        [FillingStationAccess.MembersOnly] = "members",
        [FillingStationAccess.Unknown] = "unknown",
    };

    public static readonly StationFilter Empty = new(null, new HashSet<FillingGas>(), new HashSet<FillingStationAccess>(), new HashSet<FillingStationOperator>(), false);

    public int Count => (Region is null ? 0 : 1) + Gases.Count + Accesses.Count + Operators.Count + (OutdoorOnly ? 1 : 0);

    public static StationFilter From(string uri)
    {
        var query = QueryHelpers.ParseQuery(new Uri(uri).Query);
        IEnumerable<string> Values(string key) => query.TryGetValue(key, out var values) ? values.OfType<string>() : [];

        return new StationFilter(
            Values("region").Select(v => Parse<SwissRegion>(v)).FirstOrDefault(r => r is not null),
            Values("gas").Select(v => Parse<FillingGas>(v)).OfType<FillingGas>().ToHashSet(),
            Values("zugang").Select(v => AccessKeys.FirstOrDefault(a => a.Value == v) is { Value: not null } a ? a.Key : (FillingStationAccess?)null).OfType<FillingStationAccess>().ToHashSet(),
            Values("betreiber").Select(v => Parse<FillingStationOperator>(v)).OfType<FillingStationOperator>().ToHashSet(),
            Values("aussen").Contains("1"));
    }

    public static string Key<T>(T value) where T : struct, Enum => value.ToString().ToLowerInvariant();

    /// <summary>Die Filter als Query, in fester Reihenfolge.</summary>
    public IEnumerable<KeyValuePair<string, string>> Query()
    {
        if (Region is { } region)
        {
            yield return new("region", Key(region));
        }

        foreach (var gas in Gases.Order())
        {
            yield return new("gas", Key(gas));
        }

        foreach (var access in Accesses.Order())
        {
            yield return new("zugang", AccessKeys[access]);
        }

        foreach (var op in Operators.Order())
        {
            yield return new("betreiber", Key(op));
        }

        if (OutdoorOnly)
        {
            yield return new("aussen", "1");
        }
    }

    private static T? Parse<T>(string value) where T : struct, Enum =>
        value.Length <= 20 && value.All(char.IsAsciiLetter) && Enum.TryParse<T>(value, true, out var parsed) && Enum.IsDefined(parsed) ? parsed : null;
}
