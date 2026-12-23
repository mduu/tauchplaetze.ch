using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;
using Tauchplaetze.Core.CrossCutting.Geo;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Data;
using Tauchplaetze.Core.Data.Entities;

namespace Tauchplaetze.Core.Features.FillingStations.Commands;

/// <summary>
/// Legt den Erstbestand aus `Seed/filling-stations.json` an, nur in eine leere Tabelle (Story 016, «Erstbestand»).
/// Verworfene Einträge kommen verborgen dazu: So schlägt sie der Abgleich nicht neu vor.
/// </summary>
public record SeedFillingStationsCommand;

public record SeedFillingStationsResult(int Added) : IPublicChange
{
    /// <inheritdoc />
    public bool ChangedPublicPages => Added > 0;
}

internal class SeedFillingStationsHandler(TauchplaetzeDbContext dbContext, TimeProvider time) : ICommandHandler<SeedFillingStationsCommand, SeedFillingStationsResult>
{
    private const string ResourceName = "Tauchplaetze.Core.Features.FillingStations.Seed.filling-stations.json";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    public async Task<SeedFillingStationsResult> Handle(SeedFillingStationsCommand command, CancellationToken ct = default)
    {
        if (await dbContext.FillingStations.AnyAsync(ct))
        {
            return new SeedFillingStationsResult(0);
        }

        var now = time.GetUtcNow();
        var slugs = new HashSet<string>(StringComparer.Ordinal);
        var seeds = await ReadSeed(ct);
        dbContext.FillingStations.AddRange(seeds.Select(s => Create(s, now, slugs)));
        await dbContext.SaveChangesAsync(ct);
        return new SeedFillingStationsResult(seeds.Count);
    }

    /// <summary>
    /// Ohne <see cref="FillingStation.SusvSyncedAt"/>: Der nächste Abgleich läuft sofort und bringt Texte und Telefonnummern des SUSV.
    /// Die Felder <c>Susv*</c> halten den Stand des SUSV bei der Bereinigung. Was davon abweicht, gilt als Änderung der Redaktion und bleibt.
    /// </summary>
    private static FillingStation Create(FillingStationSeed seed, DateTimeOffset now, HashSet<string> slugs)
    {
        var published = seed.Status == FillingStationStatus.Published;
        var station = new FillingStation
        {
            Id = Guid.NewGuid(),
            Slug = SlugOf(seed, slugs),
            Name = seed.Name,
            Operator = seed.Operator,
            HasOutdoorFilling = seed.OutdoorFilling,
            Access = seed.Access,
            Location = RoundedPoint(seed.Lat, seed.Lng),
            PostalCode = seed.PostalCode,
            Locality = seed.Locality,
            Canton = seed.Canton,
            WebsiteUrl = seed.Website,
            OsmId = seed.OsmId,
            Status = seed.Status,
            IsInitialStock = published,
            FirstPublishedAt = published ? now : null,
            CreatedAt = now,
            UpdatedAt = now,
            Gases = [.. (seed.Gases ?? []).Select(g => new FillingStationGas { Gas = g })],
            Translations = [.. (seed.Texts ?? []).Select(t => new FillingStationTranslation { Culture = t.Culture, FillingHours = t.FillingHours, AccessDetails = t.AccessDetails })],
        };

        if (seed.Susv is { } susv)
        {
            station.SusvId = susv.Id;
            station.SusvName = susv.Name;
            station.SusvLocality = susv.Locality;
            station.SusvWebsiteUrl = susv.Website;
            station.SusvPostalCode = susv.PostalCode;
            station.SusvAccess = susv.Access;
            station.SusvOperator = susv.Operator;
            station.SusvNitrox = susv.Nitrox;
            station.SusvOutdoorFilling = susv.OutdoorFilling;
            station.SusvLocation = RoundedPoint(susv.Lat, susv.Lng);
        }

        return station;
    }

    private static Point RoundedPoint(double lat, double lng) =>
        GeoPoints.Create(FillingStationRules.Coordinate(lat), FillingStationRules.Coordinate(lng));

    /// <summary>Zwei Stationen mit gleichem Namen unterscheidet der Ort, erst dann eine Nummer.</summary>
    private static string SlugOf(FillingStationSeed seed, HashSet<string> slugs)
    {
        var slug = FillingStationRules.SlugOf(seed.Name, $"station-{seed.OsmId?.Replace('/', '-')}");
        if (slugs.Contains(slug) && seed.Locality is { } locality)
        {
            slug = FillingStationRules.SlugOf($"{seed.Name} {locality}", slug);
        }

        return FillingStationRules.FreeSlug(slug, slugs);
    }

    private static async Task<List<FillingStationSeed>> ReadSeed(CancellationToken ct)
    {
        await using var stream = typeof(SeedFillingStationsHandler).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"Seed {ResourceName} fehlt.");
        var file = await JsonSerializer.DeserializeAsync<FillingStationSeedFile>(stream, JsonOptions, ct);
        return file?.Stations ?? [];
    }
}

internal record FillingStationSeedFile(List<FillingStationSeed> Stations);

internal record FillingStationSeed(
    string Name,
    FillingStationOperator Operator,
    FillingStationAccess Access,
    bool OutdoorFilling,
    double Lat,
    double Lng,
    string? PostalCode,
    string? Locality,
    string? Canton,
    string? Website,
    FillingStationStatus Status,
    string? OsmId,
    SusvSeed? Susv,
    List<FillingGas>? Gases,
    List<FillingStationTextSeed>? Texts);

/// <summary>Stand des SUSV bei der Bereinigung.</summary>
internal record SusvSeed(
    int Id,
    string Name,
    string? Locality,
    string? Website,
    string? PostalCode,
    FillingStationAccess Access,
    FillingStationOperator Operator,
    bool Nitrox,
    bool OutdoorFilling,
    double Lat,
    double Lng);

internal record FillingStationTextSeed(string Culture, string? FillingHours, string? AccessDetails);
