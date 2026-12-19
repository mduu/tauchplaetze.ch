using Tauchplaetze.Core.CrossCutting.Geo;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Tauchplaetze.Core.Data.Entities;
using Tauchplaetze.Core.Features.Accounts;
using Tauchplaetze.Core.Features.Accounts.Commands;
using Tauchplaetze.Core.Features.Forecasts;
using Tauchplaetze.Core.Features.Forecasts.Commands;
using Tauchplaetze.Core.Features.Forecasts.Queries;
using Tauchplaetze.Core.Features.Editorial;
using Tauchplaetze.Core.Features.Editorial.Commands;
using Tauchplaetze.Core.Features.WaterBodies;
using Tauchplaetze.Core.Features.WaterBodies.Commands;
using Tauchplaetze.Core.Features.WaterBodies.Queries;
using Tauchplaetze.Core.Tests.Sql;

namespace Tauchplaetze.Core.Tests.Features.Forecasts;

/// <remarks>Die Quellen antworten mit den echten Antworten vom 17.10.2026 (Riff Williams). Die Uhr steht auf diesem Tag.</remarks>
public class RunForecastTests(SqlServer sql) : SqlTest(sql)
{
    [SqlFact]
    public async Task Ein_Lauf_berechnet_fuenf_Tage_mit_Datenstufe_3_solange_das_Seemodell_reicht_danach_mit_Satellit_und_Wetter_und_das_Wetter_pro_Stunde()
    {
        // Arrange
        var siteId = await PrepareRiffWilliams();

        // Act
        var run = await Command<RunForecastCommand, RunForecastResult>(new RunForecastCommand());

        // Assert
        Assert.Equal(ForecastRunStatus.Succeeded, run.Status);
        var forecast = await Query<GetSiteForecastQuery, SiteForecast>(new GetSiteForecastQuery(siteId));
        Assert.Equal(Days(17, 18, 19, 20, 21), forecast.Days.Select(d => d.Date));
        Assert.All(forecast.Days.Take(4), d => Assert.Equal((3, false), (d.DataLevel, d.IsOutlook)));
        Assert.Equal((1, false), (forecast.Days[4].DataLevel, forecast.Days[4].IsOutlook));
        Assert.Equal(new DateTime(2026, 10, 17, 0, 0, 0), forecast.HourList[0].LocalTime);
        Assert.All(forecast.HourList, h => Assert.NotNull(h.WindSpeedKmh));
    }

    [SqlFact]
    public async Task Ein_Lauf_holt_den_Abfluss_der_Zufluesse_aber_nicht_der_Pegelstationen_des_Sees()
    {
        // Arrange: Der Zürichsee hat den Zufluss 2104 und die Pegelstationen 2209 und 2014.
        await PrepareRiffWilliams();

        // Act
        await Command<RunForecastCommand, RunForecastResult>(new RunForecastCommand());

        // Assert
        Assert.Contains(Sql.Sources.Requests, url => url.Contains("locations=2104&parameters=flow", StringComparison.Ordinal));
        Assert.DoesNotContain(Sql.Sources.Requests, url => url.Contains("locations=2209&", StringComparison.Ordinal) || url.Contains("locations=2014&", StringComparison.Ordinal));
    }

    [SqlFact]
    public async Task Ein_Lauf_speichert_die_Stroemung_aus_dem_Seemodell_und_ohne_Werte_bleibt_sie_leer()
    {
        // Arrange: Die Antwort vom 17.10.2026 hatte noch keine Strömung (alle `u`/`v` leer).
        var siteId = await PrepareRiffWilliams();
        await Command<RunForecastCommand, RunForecastResult>(new RunForecastCommand());
        var withoutCurrent = (await Query<GetSiteForecastQuery, SiteForecast>(new GetSiteForecastQuery(siteId))).Days[0];
        Sql.Sources.Overrides["simulations/depthtime/delft3d-flow/"] = WithCurrent(TestData.Read("alplakes", "depthtime-delft3d-flow-zurich.json"), east: 0.06, north: 0.08);
        Sql.Sources.Overrides["simulations/metadata"] = NewModelRun(TestData.Read("alplakes", "metadata-3d-20261019.json"));

        // Act
        await Command<RunForecastCommand, RunForecastResult>(new RunForecastCommand());

        // Assert
        var today = (await Query<GetSiteForecastQuery, SiteForecast>(new GetSiteForecastQuery(siteId))).Days[0];
        Assert.Equal((null, null, null), (withoutCurrent.CurrentSpeed, withoutCurrent.CurrentDirection, withoutCurrent.CurrentLevel));
        Assert.Equal((0.1m, 37, CurrentLevel.Noticeable), (today.CurrentSpeed, today.CurrentDirection, today.CurrentLevel));
    }

    [SqlFact]
    public async Task Am_ersten_Tag_stimmen_Sprungschicht_und_Temperatur_in_der_Tiefe_mit_dem_Seemodell()
    {
        // Arrange
        var siteId = await PrepareRiffWilliams();

        // Act
        await Command<RunForecastCommand, RunForecastResult>(new RunForecastCommand());

        // Assert
        var today = (await Query<GetSiteForecastQuery, SiteForecast>(new GetSiteForecastQuery(siteId))).Days[0];
        Assert.Equal(ProfileSource.Model3d, today.ProfileSource);
        Assert.InRange(today.SurfaceTemperature!.Value, 18m, 19m);
        Assert.InRange(today.TemperatureAt20m!.Value, 13m, 14m);
        Assert.InRange(today.ThermoclineTop!.Value, 12m, 15m);
        Assert.NotNull(today.WindBeaufort);
    }

    [SqlFact]
    public async Task Endet_das_Seemodell_am_Platz_im_Flachwasser_gilt_das_Profil_100_m_weiter_draussen()
    {
        // Arrange: Am Ufer liegt der nächste Gitterpunkt oft im Flachwasser. Bei Sisikon endete das Profil am 22.10.2026 bei 1.5 m.
        var siteId = await PrepareRiffWilliams();
        Sql.Sources.Overrides["/47.2849/8.6085"] = Shallow(TestData.Read("alplakes", "depthtime-delft3d-flow-zurich.json"), maxDepth: 1.5);

        // Act
        await Command<RunForecastCommand, RunForecastResult>(new RunForecastCommand());

        // Assert
        var today = (await Query<GetSiteForecastQuery, SiteForecast>(new GetSiteForecastQuery(siteId))).Days[0];
        Assert.Equal((ProfileSource.Model3d, (byte)3), (today.ProfileSource, today.DataLevel));
        Assert.NotNull(today.TemperatureAt30m);
        Assert.InRange(today.ThermoclineTop!.Value, 12m, 15m);
        Assert.Contains(Sql.Sources.Requests, url => url.Contains("simulations/depthtime/delft3d-flow/", StringComparison.Ordinal) && url.EndsWith("/47.2843/8.6075", StringComparison.Ordinal));
        Assert.Equal(2, Sql.Sources.Requests.Count(url => url.Contains("simulations/depthtime/delft3d-flow/", StringComparison.Ordinal)));
    }

    [SqlFact]
    public async Task Die_Klarheit_kommt_von_Sentinel_2_50_m_vor_dem_Ufer_ohne_Uferfaktor_und_ohne_zweiten_Call()
    {
        // Arrange
        var siteId = await PrepareRiffWilliams();

        // Act
        var run = await Command<RunForecastCommand, RunForecastResult>(new RunForecastCommand());

        // Assert
        var today = (await Query<GetSiteForecastQuery, SiteForecast>(new GetSiteForecastQuery(siteId))).Days[0];
        Assert.Equal(ForecastRunStatus.Succeeded, run.Status);
        Assert.Equal((ClaritySource.Sentinel2Shore, new DateOnly(2026, 10, 15)), (today.ClaritySource, today.SecchiObservedAt));
        Assert.Equal(today.SecchiDepth, today.SecchiDepthShore);
        Assert.Equal(5.4m, today.SecchiDepthShore);
        Assert.Contains(Sql.Sources.Requests, url => url.Contains("/sentinel2/Z490/47.2846/8.6080/", StringComparison.Ordinal));
        Assert.DoesNotContain(Sql.Sources.Requests, url => url.Contains("/sentinel2/Z490/47.2843/8.6075/", StringComparison.Ordinal));
    }

    [SqlFact]
    public async Task Hat_der_Wert_50_m_vor_dem_Ufer_nur_2_Pixel_gilt_der_Wert_bei_100_m_mit_hoechstens_zwei_Calls()
    {
        // Arrange
        var siteId = await PrepareRiffWilliams();
        Sql.Sources.Overrides["/Z490/47.2846/8.6080/"] = """
            [{"time":"2026-10-15T10:30:19+00:00","value":{"mean":4.1,"median":4.1,"min":4.0,"max":4.2,"std":0.1,"count":2}}]
            """;

        // Act
        await Command<RunForecastCommand, RunForecastResult>(new RunForecastCommand());

        // Assert
        var today = (await Query<GetSiteForecastQuery, SiteForecast>(new GetSiteForecastQuery(siteId))).Days[0];
        Assert.Equal(5.5m, today.SecchiDepthShore);
        Assert.Equal(2, Sql.Sources.Requests.Count(url => url.Contains("/sentinel2/Z490/", StringComparison.Ordinal)));
        Assert.Equal(1, Sql.Sources.Requests.Count(url => url.Contains("remotesensing/metadata", StringComparison.Ordinal)));
    }

    [SqlFact]
    public async Task Liefert_Sentinel_2_rund_um_den_Platz_keine_Werte_ist_das_kein_Fehler_und_Sentinel_3_gilt()
    {
        // Arrange
        var siteId = await PrepareRiffWilliams();
        Sql.Sources.Overrides["/sentinel2/Z490/"] = "[]";

        // Act
        var run = await Command<RunForecastCommand, RunForecastResult>(new RunForecastCommand());

        // Assert
        Assert.Equal(ForecastRunStatus.Succeeded, run.Status);
        var today = (await Query<GetSiteForecastQuery, SiteForecast>(new GetSiteForecastQuery(siteId))).Days[0];
        Assert.Equal(ClaritySource.Sentinel3Lake, today.ClaritySource);
        Assert.Equal(6, Sql.Sources.Requests.Count(url => url.Contains("/sentinel2/Z490/", StringComparison.Ordinal)));
    }

    [SqlFact]
    public async Task Liefern_50_und_100_m_Richtung_Seemitte_keine_Werte_gilt_der_Wert_in_gedrehter_Richtung()
    {
        // Arrange: Führt die Richtung zur Seemitte dem Ufer entlang, liegen 50 und 100 m auf maskierten Pixeln (Terlinden, 22.10.2026).
        var siteId = await PrepareRiffWilliams();
        Sql.Sources.Overrides["/Z490/47.2846/8.6080/"] = "[]";
        Sql.Sources.Overrides["/Z490/47.2843/8.6075/"] = "[]";

        // Act
        await Command<RunForecastCommand, RunForecastResult>(new RunForecastCommand());

        // Assert
        var today = (await Query<GetSiteForecastQuery, SiteForecast>(new GetSiteForecastQuery(siteId))).Days[0];
        Assert.Equal((ClaritySource.Sentinel2Shore, 5.5m), (today.ClaritySource, today.SecchiDepthShore));
        Assert.Contains(Sql.Sources.Requests, url => url.Contains("/sentinel2/Z490/47.2850/8.6072/", StringComparison.Ordinal));
        Assert.Equal(3, Sql.Sources.Requests.Count(url => url.Contains("/sentinel2/Z490/", StringComparison.Ordinal)));
    }

    [SqlFact]
    public async Task Ein_eigener_Satellitenpunkt_gibt_fuer_Sentinel_2_nur_die_Richtung()
    {
        // Arrange
        var siteId = await PrepareRiffWilliams();
        await Sql.Arrange(async db =>
        {
            var site = await db.DiveSites.SingleAsync(d => d.Id == siteId);
            site.SatellitePoint = GeoPoints.Create(47.2849, 8.6200);
        });

        // Act
        await Command<RunForecastCommand, RunForecastResult>(new RunForecastCommand());

        // Assert
        Assert.Contains(Sql.Sources.Requests, url => url.Contains("/sentinel2/Z490/47.2849/8.6092/", StringComparison.Ordinal));
        Assert.DoesNotContain(Sql.Sources.Requests, url => url.Contains("/sentinel2/Z490/47.2849/8.6200/", StringComparison.Ordinal));
    }

    [SqlFact]
    public async Task Eine_unlesbare_Antwort_ist_ein_gescheiterter_Call_der_Lauf_rechnet_weiter_und_die_Antwort_liegt_im_Ordner_des_Laufs()
    {
        // Arrange
        var siteId = await PrepareRiffWilliams();
        Sql.Sources.Overrides["remotesensing/metadata"] = "<html>Wartung</html>";

        // Act
        var run = await Command<RunForecastCommand, RunForecastResult>(new RunForecastCommand());

        // Assert
        Assert.Equal(ForecastRunStatus.PartiallySucceeded, run.Status);
        Assert.Contains(Sql.RawData.Files.Keys, path => path.EndsWith("/alplakes/remotesensing-metadata.json", StringComparison.Ordinal));
        var today = (await Query<GetSiteForecastQuery, SiteForecast>(new GetSiteForecastQuery(siteId))).Days[0];
        Assert.NotNull(today.DiveIndex);
    }

    [SqlFact]
    public async Task Ohne_Sentinel_2_macht_ein_Sentinel_3_Wert_aelter_als_14_Tage_die_Klarheit_unbekannt_und_der_Index_bleibt()
    {
        // Arrange
        var siteId = await PrepareRiffWilliams();
        Sql.Sources.Failing = "/Z490/";

        // Act
        await Command<RunForecastCommand, RunForecastResult>(new RunForecastCommand());

        // Assert
        var days = (await Query<GetSiteForecastQuery, SiteForecast>(new GetSiteForecastQuery(siteId))).Days;
        var today = days[0];
        Assert.Equal((VisibilityIndicator.Unknown, new DateOnly(2026, 9, 27)), (today.VisibilityIndicator, today.SecchiObservedAt));
        Assert.Equal((1, true), (days[4].DataLevel, days[4].IsOutlook));
        Assert.Null(today.SecchiDepth);
        Assert.NotNull(today.DiveIndex);
        Assert.Contains(ReasonCode.ClarityUnknown, today.Reasons);
    }

    [SqlFact]
    public async Task Ein_zweiter_Lauf_am_selben_Tag_ersetzt_die_Werte_statt_neue_Tage_oder_Stunden_anzulegen()
    {
        // Arrange
        var siteId = await PrepareRiffWilliams();
        await Command<RunForecastCommand, RunForecastResult>(new RunForecastCommand());

        // Act
        await Command<RunForecastCommand, RunForecastResult>(new RunForecastCommand());

        // Assert
        var forecast = await Query<GetSiteForecastQuery, SiteForecast>(new GetSiteForecastQuery(siteId));
        Assert.Equal(5, forecast.Days.Count);
        Assert.Equal(120, forecast.HourList.Count);
    }

    [SqlFact]
    public async Task Ohne_neuen_Stand_des_Seemodells_holt_ein_zweiter_Lauf_am_selben_Tag_kein_Profil_rechnet_dieselben_Werte_und_legt_die_Antwort_in_seinen_Ordner()
    {
        // Arrange
        var siteId = await PrepareRiffWilliams();
        await Command<RunForecastCommand, RunForecastResult>(new RunForecastCommand());
        var first = (await Query<GetSiteForecastQuery, SiteForecast>(new GetSiteForecastQuery(siteId))).Days[0];
        Sql.Sources.Requests.Clear();

        // Act
        var second = await Command<RunForecastCommand, RunForecastResult>(new RunForecastCommand());

        // Assert
        var today = (await Query<GetSiteForecastQuery, SiteForecast>(new GetSiteForecastQuery(siteId))).Days[0];
        Assert.DoesNotContain(Sql.Sources.Requests, IsModelProfile);
        Assert.Equal(ForecastRunStatus.Succeeded, second.Status);
        Assert.Equal((first.DiveIndex, first.TemperatureAt20m, first.ThermoclineTop), (today.DiveIndex, today.TemperatureAt20m, today.ThermoclineTop));
        Assert.Contains(Sql.RawData.Files.Keys, path => path.StartsWith($"2026-10-17/{second.RunId}/alplakes/3d-delft3d-flow-", StringComparison.Ordinal));
    }

    [SqlFact]
    public async Task Mit_neuem_Stand_des_Seemodells_holt_ein_zweiter_Lauf_am_selben_Tag_das_Profil_neu()
    {
        // Arrange
        await PrepareRiffWilliams();
        await Command<RunForecastCommand, RunForecastResult>(new RunForecastCommand());
        Sql.Sources.Requests.Clear();
        Sql.Sources.Overrides["simulations/metadata"] = NewModelRun(TestData.Read("alplakes", "metadata-3d-20261019.json"));

        // Act
        await Command<RunForecastCommand, RunForecastResult>(new RunForecastCommand());

        // Assert
        Assert.Single(Sql.Sources.Requests, IsModelProfile);
    }

    [SqlFact]
    public async Task Ist_der_Stand_der_Seemodelle_unlesbar_holt_der_Lauf_jedes_Profil_und_gilt_trotzdem_als_erfolgreich()
    {
        // Arrange
        await PrepareRiffWilliams();
        await Command<RunForecastCommand, RunForecastResult>(new RunForecastCommand());
        Sql.Sources.Requests.Clear();
        Sql.Sources.Overrides["simulations/metadata"] = "<html>Wartung</html>";

        // Act
        var run = await Command<RunForecastCommand, RunForecastResult>(new RunForecastCommand());

        // Assert
        Assert.Single(Sql.Sources.Requests, IsModelProfile);
        Assert.Equal(ForecastRunStatus.Succeeded, run.Status);
    }

    [SqlFact]
    public async Task Zwei_Plaetze_in_derselben_Gitterzelle_teilen_am_naechsten_Tag_einen_Call_und_der_zweite_Lauf_dieses_Tages_braucht_keinen()
    {
        // Arrange: Riff Williams liegt 99 m von der Mitte der Zelle, der Nachbar 42 m.
        await PrepareRiffWilliams();
        await AddSiteAtZuerichsee("Nachbar in der Zelle", 47.2843, 8.6074, "Herrliberg", "ZH");
        Sql.Sources.Overrides["/47.2843/8.6074"] = WithDistance(TestData.Read("alplakes", "depthtime-delft3d-flow-zurich.json"), 41.6);
        await Command<RunForecastCommand, RunForecastResult>(new RunForecastCommand());
        var firstDay = Sql.Sources.Requests.Count(IsModelProfile);
        Sql.Time.Now = Sql.Time.Now.AddDays(1);
        Sql.Sources.Requests.Clear();

        // Act
        await Command<RunForecastCommand, RunForecastResult>(new RunForecastCommand());
        var nextDay = Sql.Sources.Requests.Count(IsModelProfile);
        Sql.Sources.Requests.Clear();
        await Command<RunForecastCommand, RunForecastResult>(new RunForecastCommand());

        // Assert
        Assert.Equal((2, 1), (firstDay, nextDay));
        Assert.DoesNotContain(Sql.Sources.Requests, IsModelProfile);
    }

    [SqlFact]
    public async Task Faellt_eine_Quelle_aus_ist_der_Lauf_ein_Teilerfolg_und_die_uebrigen_Werte_sind_gespeichert()
    {
        // Arrange
        var siteId = await PrepareRiffWilliams();
        Sql.Sources.Failing = "simulations/depthtime/";

        // Act
        var run = await Command<RunForecastCommand, RunForecastResult>(new RunForecastCommand());

        // Assert
        Assert.Equal(ForecastRunStatus.PartiallySucceeded, run.Status);
        var today = (await Query<GetSiteForecastQuery, SiteForecast>(new GetSiteForecastQuery(siteId))).Days[0];
        Assert.Equal(ProfileSource.Model1d, today.ProfileSource);
        Assert.Equal(2, today.DataLevel);
    }

    [SqlFact]
    public async Task Jede_Antwort_einer_Quelle_liegt_unveraendert_im_Ordner_des_Laufs()
    {
        // Arrange
        await PrepareRiffWilliams();

        // Act
        var run = await Command<RunForecastCommand, RunForecastResult>(new RunForecastCommand());

        // Assert
        Assert.Contains(Sql.RawData.Files.Keys, path => path.StartsWith($"2026-10-17/{run.RunId}/alplakes/3d-delft3d-flow-", StringComparison.Ordinal));
        Assert.Contains(Sql.RawData.Files.Keys, path => path.StartsWith($"2026-10-17/{run.RunId}/open-meteo/meteoswiss_icon_ch2-", StringComparison.Ordinal));
    }

    [SqlFact]
    public async Task Das_Wetter_aller_Plaetze_kommt_mit_einem_Call_pro_Modell_und_jeder_Platz_hat_seine_Stunden()
    {
        // Arrange
        await Command<SeedWaterBodiesCommand, SeedWaterBodiesResult>(new SeedWaterBodiesCommand());
        var admin = (await Command<EnsureAdminsCommand, EnsureAdminsResult>(new EnsureAdminsCommand([new AdminAccount("admin@example.org", "Admin")]))).UserIds[0];
        var lake = (await Query<GetWaterBodiesQuery, IReadOnlyList<WaterBodySummary>>(new GetWaterBodiesQuery("de"))).Single(w => w.Slug == "zuerichsee").Id;
        var sites = new List<Guid> { await AddRiffWilliams(admin) };
        foreach (var (name, latitude, longitude) in new[] { ("Ermitage", 47.3360, 8.5880), ("Halbinsel Au", 47.2500, 8.6400) })
        {
            var proposed = await Command<ProposeDiveSiteCommand, EditorialResult>(new ProposeDiveSiteCommand(admin, name, lake, latitude, longitude, null, "ZH", null));
            sites.Add(proposed.DiveSiteId!.Value);
        }

        // Act
        await Command<RunForecastCommand, RunForecastResult>(new RunForecastCommand());

        // Assert
        Assert.Single(Sql.Sources.Requests, url => url.Contains("models=meteoswiss_icon_ch2", StringComparison.Ordinal));
        foreach (var site in sites)
        {
            var forecast = await Query<GetSiteForecastQuery, SiteForecast>(new GetSiteForecastQuery(site));
            Assert.NotEmpty(forecast.HourList);
        }
    }

    [SqlFact]
    public async Task Ein_bestehender_See_ohne_Schluessel_bekommt_beim_Seed_die_von_Alplakes_und_ein_eigener_Schluessel_bleibt()
    {
        // Arrange
        await Command<SeedWaterBodiesCommand, SeedWaterBodiesResult>(new SeedWaterBodiesCommand());
        await Sql.Arrange(async db =>
        {
            var thun = await db.WaterBodies.SingleAsync(w => w.Slug == "thunersee");
            (thun.AlplakesLakeKey, thun.AlplakesSimstratKey, thun.SatellitePoint) = (null, "thun-eigen", null);
        });
        await Command<SeedWaterBodiesCommand, SeedWaterBodiesResult>(new SeedWaterBodiesCommand());
        var admin = (await Command<EnsureAdminsCommand, EnsureAdminsResult>(new EnsureAdminsCommand([new AdminAccount("admin@example.org", "Admin")]))).UserIds[0];
        var lake = (await Query<GetWaterBodiesQuery, IReadOnlyList<WaterBodySummary>>(new GetWaterBodiesQuery("de"))).Single(w => w.Slug == "thunersee").Id;
        await Command<ProposeDiveSiteCommand, EditorialResult>(new ProposeDiveSiteCommand(admin, "Spiez Bucht", lake, 46.6890, 7.6880, "Spiez", "BE", null));

        // Act
        await Command<RunForecastCommand, RunForecastResult>(new RunForecastCommand());

        // Assert
        Assert.Contains(Sql.Sources.Requests, url => url.Contains("simulations/1d/depthtime/simstrat/thun-eigen/", StringComparison.Ordinal));
        Assert.Contains(Sql.Sources.Requests, url => url.Contains("remotesensing/timeseries/thun/sentinel2/Z490/", StringComparison.Ordinal));
        Assert.Contains(Sql.Sources.Requests, url => url.Contains("remotesensing/timeseries/thun/sentinel3/Zsd_lee/46.6900/7.7200/", StringComparison.Ordinal));
    }

    [SqlFact]
    public async Task Ohne_Satellitenpunkt_fragt_der_Lauf_Sentinel_3_nicht_am_Ufer_ab()
    {
        // Arrange
        await Command<SeedWaterBodiesCommand, SeedWaterBodiesResult>(new SeedWaterBodiesCommand());
        var admin = (await Command<EnsureAdminsCommand, EnsureAdminsResult>(new EnsureAdminsCommand([new AdminAccount("admin@example.org", "Admin")]))).UserIds[0];
        var lake = (await Query<GetWaterBodiesQuery, IReadOnlyList<WaterBodySummary>>(new GetWaterBodiesQuery("de"))).Single(w => w.Slug == "silsersee").Id;
        await Command<ProposeDiveSiteCommand, EditorialResult>(new ProposeDiveSiteCommand(admin, "Isola", lake, 46.4180, 9.7470, "Sils", "GR", null));

        // Act
        await Command<RunForecastCommand, RunForecastResult>(new RunForecastCommand());

        // Assert
        Assert.DoesNotContain(Sql.Sources.Requests, url => url.Contains("/sentinel3/", StringComparison.Ordinal));
        Assert.Contains(Sql.Sources.Requests, url => url.Contains("remotesensing/timeseries/sils/sentinel2/Z490/", StringComparison.Ordinal));
    }

    [SqlFact]
    public async Task Bricht_der_Host_einen_Lauf_ab_gilt_er_als_abgebrochen_die_Werte_des_letzten_Laufs_bleiben_und_er_zaehlt_nicht_als_letzter_Lauf()
    {
        // Arrange
        var siteId = await PrepareRiffWilliams();
        var complete = await Command<RunForecastCommand, RunForecastResult>(new RunForecastCommand());
        using var shutdown = new CancellationTokenSource();
        Sql.Sources.OnRequest = url =>
        {
            if (url.Contains("alplakes", StringComparison.Ordinal) || url.Contains("simulations", StringComparison.Ordinal))
            {
                shutdown.Cancel();
            }
        };

        // Act
        var aborted = await Record.ExceptionAsync(() => Command<RunForecastCommand, RunForecastResult>(new RunForecastCommand(), shutdown.Token));

        // Assert
        Assert.IsAssignableFrom<OperationCanceledException>(aborted);
        ForecastRunStatus? stored = null;
        await Sql.Arrange(async db => stored = (await db.ForecastRuns.SingleAsync(r => r.Id != complete.RunId)).Status);
        Assert.Equal(ForecastRunStatus.Aborted, stored);
        var last = await Query<GetLastForecastRunQuery, LastForecastRun?>(new GetLastForecastRunQuery());
        Assert.Equal(complete.RunId, last!.Id);
        var today = (await Query<GetSiteForecastQuery, SiteForecast>(new GetSiteForecastQuery(siteId))).Days[0];
        Assert.Equal(3, today.DataLevel);
    }

    [SqlFact]
    public async Task Haelt_ein_anderer_Lauf_den_Lock_rechnet_der_zweite_nicht()
    {
        // Arrange
        await PrepareRiffWilliams();
        await using var other = await Sql.RunLock.TryAcquire("forecast", TestContext.Current.CancellationToken);

        // Act
        var run = await Command<RunForecastCommand, RunForecastResult>(new RunForecastCommand());

        // Assert
        Assert.True(run.Skipped);
    }

    [SqlFact]
    public async Task Jeder_Lauf_meldet_sein_Ergebnis_ohne_Trace_Kontext_im_Format_des_Alerts_auch_von_Hand_gestartet()
    {
        // Arrange
        await PrepareRiffWilliams();
        var admin = (await Command<EnsureAdminsCommand, EnsureAdminsResult>(new EnsureAdminsCommand([new AdminAccount("admin@example.org", "Admin")]))).UserIds[0];
        Sql.Logs.Clear();
        using var trace = new System.Diagnostics.Activity("forecast-run").Start();

        // Act
        var scheduled = await Command<RunForecastCommand, RunForecastResult>(new RunForecastCommand());
        var manual = await Command<StartForecastRunCommand, StartForecastRunResult>(new StartForecastRunCommand(admin));

        // Assert
        var lines = Sql.Logs.Entries.Where(e => e.Message.StartsWith("Forecast run ", StringComparison.Ordinal)).ToList();
        Assert.Equal([scheduled.RunId, manual.Run!.RunId], lines.Select(l => (Guid?)Guid.Parse(l.Message["Forecast run ".Length..].Split(':')[0])));
        Assert.All(lines, l => Assert.Matches(@"^Forecast run [0-9a-fA-F-]+: (Succeeded|PartiallySucceeded)", l.Message));
        Assert.All(lines, l => Assert.False(l.InTrace));
        Assert.Same(trace, System.Diagnostics.Activity.Current);
    }

    [SqlFact]
    public async Task Von_Hand_startet_nur_ein_Admin_den_Prognose_Lauf_und_nur_Admins_sehen_die_Laeufe()
    {
        // Arrange
        await PrepareRiffWilliams();
        var admin = (await Command<EnsureAdminsCommand, EnsureAdminsResult>(new EnsureAdminsCommand([new AdminAccount("admin@example.org", "Admin")]))).UserIds[0];
        await Command<RegisterCommand, AccountResult>(new RegisterCommand("anna@example.org", "Felswand-auf-25m", "Anna", "de", "/c?user={user}&token={token}"));
        var anna = Uri.UnescapeDataString(new Uri(Sql.Mail.LinkTo("anna@example.org")).Query.TrimStart('?').Split('&')[0]["user=".Length..]);

        // Act
        var byContributor = await Command<StartForecastRunCommand, StartForecastRunResult>(new StartForecastRunCommand(anna));
        var runsAfterContributor = await Query<GetForecastRunsQuery, IReadOnlyList<ForecastRunSummary>>(new GetForecastRunsQuery(admin));
        var byAdmin = await Command<StartForecastRunCommand, StartForecastRunResult>(new StartForecastRunCommand(admin));
        var runsForContributor = await Query<GetForecastRunsQuery, IReadOnlyList<ForecastRunSummary>>(new GetForecastRunsQuery(anna));
        var runsForAdmin = await Query<GetForecastRunsQuery, IReadOnlyList<ForecastRunSummary>>(new GetForecastRunsQuery(admin));

        // Assert
        Assert.Equal((AccountError.NotAllowed, null), (byContributor.Error, byContributor.Run));
        Assert.Empty(runsAfterContributor);
        Assert.Equal(ForecastRunStatus.Succeeded, byAdmin.Run!.Status);
        Assert.Empty(runsForContributor);
        Assert.Single(runsForAdmin);
    }

    [SqlFact]
    public async Task Ein_Lauf_schreibt_den_Median_des_Gewaessers_fuer_heute_und_ein_zweiter_Lauf_am_selben_Tag_keine_zweite_Zeile()
    {
        // Arrange
        var siteId = await PrepareRiffWilliams();
        var lake = (await Query<GetWaterBodiesQuery, IReadOnlyList<WaterBodySummary>>(new GetWaterBodiesQuery("de"))).Single(w => w.Slug == "zuerichsee").Id;

        // Act
        await Command<RunForecastCommand, RunForecastResult>(new RunForecastCommand());
        await Command<RunForecastCommand, RunForecastResult>(new RunForecastCommand());

        // Assert
        var today = (await Query<GetSiteForecastQuery, SiteForecast>(new GetSiteForecastQuery(siteId))).Days[0];
        var point = Assert.Single((await Query<GetWaterBodyIndexHistoryQuery, WaterBodyIndexHistory>(new GetWaterBodyIndexHistoryQuery(lake))).Years.Single().Points);
        Assert.Equal((new DateOnly(2026, 10, 17), today.DiveIndex, 1), (point.Date, (decimal?)point.MedianIndex, point.Sites));
    }

    [SqlFact]
    public async Task Sagt_das_BAFU_uebermorgen_Hochwasser_am_Zufluss_voraus_sinkt_der_Index_uebermorgen_nur_nahe_der_Muendung()
    {
        // Arrange: Linth – Weesen (2104) mündet bei Schmerikon. Bollingen liegt 4 km davon, Riff Williams 26 km.
        var siteId = await PrepareRiffWilliams();
        var nearId = await AddSiteAtZuerichsee("Bollingen", 47.2185, 8.8950, "Rapperswil-Jona", "SG");
        await Command<RunForecastCommand, RunForecastResult>(new RunForecastCommand());
        var before = (await Query<GetSiteForecastQuery, SiteForecast>(new GetSiteForecastQuery(siteId))).Days;
        var nearBefore = (await Query<GetSiteForecastQuery, SiteForecast>(new GetSiteForecastQuery(nearId))).Days;
        await Sql.Arrange(db =>
        {
            db.HydroHours.AddRange(Enumerable.Range(0, 24).Select(hour => new HydroHour
            {
                StationId = "2104",
                Kind = HydroSeriesKind.Forecast,
                Hour = new DateTimeOffset(2026, 10, 18, 22, 0, 0, TimeSpan.Zero).AddHours(hour),
                Discharge = 2000,
                ImportedAt = FixedTime.SpikeDay,
            }));
            return db.SaveChangesAsync(TestContext.Current.CancellationToken);
        });

        // Act
        await Command<RunForecastCommand, RunForecastResult>(new RunForecastCommand());

        // Assert
        var after = (await Query<GetSiteForecastQuery, SiteForecast>(new GetSiteForecastQuery(siteId))).Days;
        var nearAfter = (await Query<GetSiteForecastQuery, SiteForecast>(new GetSiteForecastQuery(nearId))).Days;
        Assert.Equal(nearBefore[0].DiveIndex, nearAfter[0].DiveIndex);
        Assert.Equal(nearBefore[1].DiveIndex, nearAfter[1].DiveIndex);
        Assert.True(nearAfter[2].DiveIndex < nearBefore[2].DiveIndex, $"{nearAfter[2].DiveIndex} < {nearBefore[2].DiveIndex}");
        Assert.Contains(ReasonCode.TurbidAfterRain, nearAfter[2].Reasons);
        Assert.Equal(before[2].DiveIndex, after[2].DiveIndex);
    }

    [SqlFact]
    public async Task Ein_Flussplatz_rechnet_mit_der_Station_seiner_Kachel_auch_wenn_sie_nicht_am_Gewaesser_haengt()
    {
        // Arrange: Strandbad Rheinfelden mit eingetragener Station 2104 (Linth, Zufluss des Zürichsees). Dort fliesst gerade das Vierfache des Üblichen.
        await Command<SeedWaterBodiesCommand, SeedWaterBodiesResult>(new SeedWaterBodiesCommand());
        var admins = await Command<EnsureAdminsCommand, EnsureAdminsResult>(new EnsureAdminsCommand([new AdminAccount("admin@example.org", "Admin")]));
        var rhein = (await Query<GetWaterBodiesQuery, IReadOnlyList<WaterBodySummary>>(new GetWaterBodiesQuery("de"))).Single(w => w.Slug == "rhein").Id;
        var siteId = (await Command<ProposeDiveSiteCommand, EditorialResult>(
            new ProposeDiveSiteCommand(admins.UserIds[0], "Strandbad", rhein, 47.55164, 7.7767, "Rheinfelden", "AG", null))).DiveSiteId!.Value;
        await Sql.Arrange(async db =>
        {
            (await db.DiveSites.SingleAsync(s => s.Id == siteId)).InflowStationOverride = "2104";
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        });
        Sql.Sources.Overrides["locations=2104&parameters=flow"] = WithLatestFlow(TestData.Read("hydro", "daterange-2104-flow.json"), times: 4);

        // Act
        await Command<RunForecastCommand, RunForecastResult>(new RunForecastCommand());

        // Assert
        var today = (await Query<GetSiteForecastQuery, SiteForecast>(new GetSiteForecastQuery(siteId))).Days[0];
        Assert.Contains(ReasonCode.StrongCurrent, today.Reasons);
    }

    [SqlFact]
    public async Task Ist_der_Messwert_am_Fluss_veraltet_rechnet_der_Platz_heute_und_an_kuenftigen_Tagen_mit_der_Vorhersage()
    {
        // Arrange: Station 2104, letzter Messwert rund 9 Stunden alt. Das BAFU sagt für heute und die nächsten Tage viel Wasser voraus.
        await Command<SeedWaterBodiesCommand, SeedWaterBodiesResult>(new SeedWaterBodiesCommand());
        var admins = await Command<EnsureAdminsCommand, EnsureAdminsResult>(new EnsureAdminsCommand([new AdminAccount("admin@example.org", "Admin")]));
        var rhein = (await Query<GetWaterBodiesQuery, IReadOnlyList<WaterBodySummary>>(new GetWaterBodiesQuery("de"))).Single(w => w.Slug == "rhein").Id;
        var siteId = (await Command<ProposeDiveSiteCommand, EditorialResult>(
            new ProposeDiveSiteCommand(admins.UserIds[0], "Strandbad", rhein, 47.55164, 7.7767, "Rheinfelden", "AG", null))).DiveSiteId!.Value;
        await Sql.Arrange(async db =>
        {
            (await db.DiveSites.SingleAsync(s => s.Id == siteId)).InflowStationOverride = "2104";
            db.HydroHours.AddRange(Enumerable.Range(0, 72).Select(hour => new HydroHour
            {
                StationId = "2104",
                Kind = HydroSeriesKind.Forecast,
                Hour = new DateTimeOffset(2026, 10, 16, 22, 0, 0, TimeSpan.Zero).AddHours(hour),
                Discharge = 2000,
                ImportedAt = FixedTime.SpikeDay,
            }));
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        });
        Sql.Sources.Overrides["locations=2104&parameters=flow"] = Older(TestData.Read("hydro", "daterange-2104-flow.json"), hours: 12);

        // Act
        await Command<RunForecastCommand, RunForecastResult>(new RunForecastCommand());

        // Assert
        var days = (await Query<GetSiteForecastQuery, SiteForecast>(new GetSiteForecastQuery(siteId))).Days;
        Assert.All(days.Take(3), day =>
        {
            Assert.NotNull(day.DiveIndex);
            Assert.Equal(2, day.DataLevel);
            Assert.Contains(ReasonCode.StrongCurrent, day.Reasons);
        });
    }

    private async Task<Guid> AddSiteAtZuerichsee(string name, double latitude, double longitude, string municipality, string canton)
    {
        var waterBodies = await Query<GetWaterBodiesQuery, IReadOnlyList<WaterBodySummary>>(new GetWaterBodiesQuery("de"));
        var lake = waterBodies.Single(w => w.Slug == "zuerichsee").Id;
        var admins = await Command<EnsureAdminsCommand, EnsureAdminsResult>(new EnsureAdminsCommand([new AdminAccount("admin@example.org", "Admin")]));
        var result = await Command<ProposeDiveSiteCommand, EditorialResult>(
            new ProposeDiveSiteCommand(admins.UserIds[0], name, lake, latitude, longitude, municipality, canton, null));
        return result.DiveSiteId ?? throw new InvalidOperationException(string.Join(", ", result.Errors));
    }

    private async Task<Guid> PrepareRiffWilliams()
    {
        await Command<SeedWaterBodiesCommand, SeedWaterBodiesResult>(new SeedWaterBodiesCommand());
        var admins = await Command<EnsureAdminsCommand, EnsureAdminsResult>(new EnsureAdminsCommand([new AdminAccount("admin@example.org", "Admin")]));
        return await AddRiffWilliams(admins.UserIds[0]);
    }

    /// <summary>Der Stand der 3D-Modelle nach einem neuen Modelllauf: Das Ende des Zeitraums liegt einen Tag später.</summary>
    private static string NewModelRun(string metadata) => metadata.Replace("\"end_date\":\"2026-10-23\"", "\"end_date\":\"2026-10-24\"", StringComparison.Ordinal);

    private static string WithDistance(string json, double meters)
    {
        var root = JsonNode.Parse(json)!;
        root["distance"]!["data"] = meters;
        return root.ToJsonString();
    }

    private static bool IsModelProfile(string url) => url.Contains("simulations/depthtime/delft3d-flow/", StringComparison.Ordinal);

    private static string Older(string json, double hours)
    {
        var root = JsonNode.Parse(json)!;
        foreach (var point in root["payload"]!.AsArray())
        {
            point!["timestamp"] = point["timestamp"]!.GetValue<long>() - (long)(hours * 3600);
        }

        return root.ToJsonString();
    }

    private static string WithLatestFlow(string json, double times)
    {
        var root = JsonNode.Parse(json)!;
        var payload = root["payload"]!.AsArray();
        var latest = payload[^1]!;
        latest["val"] = latest["val"]!.GetValue<double>() * times;
        return root.ToJsonString();
    }

    private static string WithCurrent(string json, double east, double north)
    {
        var root = JsonNode.Parse(json)!;
        var variables = root["variables"]!;
        var rows = variables["temperature"]!["data"]!.AsArray();
        JsonArray Filled(double value) =>
            [.. rows.Select(row => (JsonNode)new JsonArray([.. row!.AsArray().Select(_ => (JsonNode?)value)]))];
        variables["u"] = new JsonObject { ["data"] = Filled(east), ["unit"] = "m/s" };
        variables["v"] = new JsonObject { ["data"] = Filled(north), ["unit"] = "m/s" };
        return root.ToJsonString();
    }

    private static string Shallow(string json, double maxDepth)
    {
        var root = JsonNode.Parse(json)!;
        var depths = root["depth"]!["data"]!.AsArray();
        var rows = root["variables"]!["temperature"]!["data"]!.AsArray();
        for (var i = 0; i < depths.Count; i++)
        {
            if (depths[i]!.GetValue<double>() > maxDepth)
            {
                rows[i] = new JsonArray([.. rows[i]!.AsArray().Select(_ => (JsonNode?)null)]);
            }
        }

        return root.ToJsonString();
    }

    private static IEnumerable<DateOnly> Days(params int[] october) => october.Select(day => new DateOnly(2026, 10, day));
}
