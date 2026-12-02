using Microsoft.EntityFrameworkCore;
using Tauchplaetze.Core.CrossCutting.Caching;
using Tauchplaetze.Core.CrossCutting.Time;
using Tauchplaetze.Core.Data;
using Tauchplaetze.Core.Data.Entities;

namespace Tauchplaetze.Core.Features.Forecasts;

/// <summary>Die Stationen eines Platzes: Abfluss am Fluss, Pegel am See. Die Schwellen des Abflusses nur, wenn der Platz eigene hat.</summary>
internal sealed record SiteStations(string? DischargeStationId, string? DischargeStationName, DischargeThresholds? SiteThresholds, WaterBodyHydroStation? LevelStation);

/// <summary>Der neueste Abfluss einer Station und ihre Stunden seit Beginn der 7-Tage-Kurve.</summary>
internal sealed record StationDischarge(HydroReading Reading, IReadOnlyList<HydroHour> Hours);

/// <summary>Messwerte und Stationen für die Platzseiten aus dem Daten-Cache. Alle Plätze an derselben Station und alle Sprachen teilen sich einen Eintrag.</summary>
internal sealed class PublicHydroData(PublicDataCache cache)
{
    /// <summary>So viele Tage zeigt die Platzseite beim Abfluss.</summary>
    public const int DischargeDays = 7;

    public async Task<SiteStations?> StationsOf(Guid siteId, CancellationToken ct) =>
        (await cache.Get("hydro-stations", [], LoadStations, ct)).GetValueOrDefault(siteId);

    public Task<StationDischarge?> Discharge(string stationId, CancellationToken ct) =>
        cache.Get($"discharge:{stationId}", [PublicCacheTags.Discharge], (db, today, c) => LoadDischarge(db, stationId, today, c), ct);

    public Task<LakeLevelReading?> LakeLevel(string stationId, CancellationToken ct) =>
        cache.Get<LakeLevelReading?>($"lake-level:{stationId}", [PublicCacheTags.LakeLevel], (db, _, c) => db.LakeLevelReadings.AsNoTracking().SingleOrDefaultAsync(r => r.StationId == stationId, c), ct);

    private static async Task<IReadOnlyDictionary<Guid, SiteStations>> LoadStations(TauchplaetzeDbContext dbContext, DateOnly today, CancellationToken ct)
    {
        var sites = await dbContext.DiveSites
            .AsNoTracking()
            .Select(s => new { s.Id, s.Location, s.InflowStationOverride, s.WaterBodyId, s.DischargeLowFrom, s.DischargeMediumFrom, s.DischargeStrongFrom })
            .ToListAsync(ct);
        var waterBodyIds = sites.Select(s => s.WaterBodyId).Distinct().ToList();
        var types = await dbContext.WaterBodies
            .Where(w => waterBodyIds.Contains(w.Id))
            .ToDictionaryAsync(w => w.Id, w => w.WaterBodyType, ct);
        var stations = (await dbContext.WaterBodyHydroStations
            .AsNoTracking()
            .Where(h => waterBodyIds.Contains(h.WaterBodyId))
            .ToListAsync(ct))
            .ToLookup(h => h.WaterBodyId);

        return sites.ToDictionary(s => s.Id, s =>
        {
            var type = types[s.WaterBodyId];
            var atWater = stations[s.WaterBodyId];
            var discharge = DischargeStations.For(s.Location, s.InflowStationOverride, type, atWater);
            return new SiteStations(
                discharge,
                discharge is null ? null : atWater.FirstOrDefault(h => h.StationId == discharge)?.Name ?? discharge,
                s is { DischargeLowFrom: { } low, DischargeMediumFrom: { } medium, DischargeStrongFrom: { } strong } ? new DischargeThresholds(low, medium, strong) : null,
                LakeLevelStations.For(s.Location, type, atWater));
        });
    }

    private static async Task<StationDischarge?> LoadDischarge(TauchplaetzeDbContext dbContext, string stationId, DateOnly today, CancellationToken ct)
    {
        var reading = await dbContext.HydroReadings.AsNoTracking().SingleOrDefaultAsync(r => r.StationId == stationId, ct);
        if (reading is null)
        {
            return null;
        }

        var since = SwissTime.ToUtc(today.AddDays(1 - DischargeDays), 0);
        var hours = await dbContext.HydroHours
            .AsNoTracking()
            .Where(h => h.StationId == stationId && h.Hour >= since)
            .OrderBy(h => h.Hour)
            .ToListAsync(ct);
        return new StationDischarge(reading, hours);
    }
}
