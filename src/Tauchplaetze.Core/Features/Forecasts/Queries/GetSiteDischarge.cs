using Tauchplaetze.Core.CrossCutting.Time;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Data.Entities;
using Tauchplaetze.Core.Features.Forecasts.Calculation;

namespace Tauchplaetze.Core.Features.Forecasts.Queries;

/// <summary>
/// Der Abfluss an einem Flussplatz: neuester Messwert, Einordnung, Trend, 48 Stunden und 7 Tage, dazu die Wassertemperatur der Station.
/// <c>null</c> an einem See, ohne Station oder ohne Messwert.
/// </summary>
public record GetSiteDischargeQuery(Guid DiveSiteId);

internal class GetSiteDischargeHandler(PublicHydroData hydro, TimeProvider time) : IQueryHandler<GetSiteDischargeQuery, SiteDischarge?>
{
    /// <summary>Ein älterer Messwert gilt als veraltet. Der Import läuft alle 30 Minuten, das BAFU liefert alle 10 Minuten.</summary>
    public static readonly TimeSpan StaleAfter = TimeSpan.FromHours(2);

    private const int CurveHours = 48;

    public async Task<SiteDischarge?> Handle(GetSiteDischargeQuery query, CancellationToken ct = default)
    {
        if (await hydro.StationsOf(query.DiveSiteId, ct) is not { DischargeStationId: { } stationId } stations
            || await hydro.Discharge(stationId, ct) is not { } data)
        {
            return null;
        }

        var reading = data.Reading;
        var now = time.GetUtcNow();
        var today = SwissTime.Today(time);
        var measured = data.Hours.Where(h => h.Kind == HydroSeriesKind.Measured).ToList();

        var siteThresholds = stations.SiteThresholds;
        var thresholds = DischargeRules.ThresholdsFor(siteThresholds, reading.Median30Days);
        var curveStart = DischargeRules.StartOfHour(now).AddHours(1 - CurveHours);
        var forecastHours = data.Hours.Where(h => h.Kind == HydroSeriesKind.Forecast && h.Hour >= DischargeRules.StartOfHour(now)).ToList();

        return new SiteDischarge(
            stationId,
            stations.DischargeStationName ?? stationId,
            reading.Discharge,
            reading.MeasuredAt,
            now - reading.MeasuredAt > StaleAfter,
            thresholds is null ? null : DischargeRules.LevelOf(reading.Discharge, thresholds),
            thresholds,
            siteThresholds is not null,
            reading.Median30Days,
            reading.DischargeThreeHoursBefore is { } before ? DischargeRules.TrendOf(reading.Discharge, before) : null,
            reading.Discharge - reading.DischargeThreeHoursBefore,
            [.. measured.Where(h => h.Hour >= curveStart).Select(h => new DischargeHour(h.Hour, h.Discharge))],
            [.. measured
                .GroupBy(h => SwissTime.DayOf(h.Hour))
                .Select(g => new DischargeDay(g.Key, Math.Round(g.Average(h => h.Discharge), 1)))],
            [.. forecastHours.Select(h => new DischargeHour(h.Hour, h.Discharge))],
            reading is { Temperature: { } temperature, TemperatureMeasuredAt: { } measuredAt }
                ? new WaterTemperature(temperature, measuredAt, now - measuredAt > StaleAfter)
                : null,
            Forecast(reading, forecastHours, thresholds, today));
    }

    /// <remarks>Heute zählt der Messwert wie in der Kachel, nicht das Mittel der restlichen Stunden. So sagen Kachel und Tagesleiste dasselbe.</remarks>
    private static DischargeForecast? Forecast(HydroReading reading, List<HydroHour> hours, DischargeThresholds? thresholds, DateOnly today)
    {
        if (reading.ForecastIssuedAt is not { } issuedAt || hours.Count == 0)
        {
            return null;
        }

        return new DischargeForecast(
            issuedAt,
            reading.ForecastOfficial ?? false,
            [.. hours
                .GroupBy(h => SwissTime.DayOf(h.Hour))
                .Select(g => Day(g.Key, g.Key == today ? reading.Discharge : Math.Round(g.Average(h => h.Discharge), 1), thresholds))]);
    }

    private static DischargeForecastDay Day(DateOnly date, decimal mean, DischargeThresholds? thresholds) =>
        new(date, mean, thresholds is null ? null : DischargeRules.LevelOf(mean, thresholds));
}
