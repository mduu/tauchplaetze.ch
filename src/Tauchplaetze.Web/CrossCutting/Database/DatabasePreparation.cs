using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Features.Accounts.Commands;
using Tauchplaetze.Core.Features.Analytics.Commands;
using Tauchplaetze.Core.Features.Editorial.Commands;
using Tauchplaetze.Core.Features.FillingStations.Commands;
using Tauchplaetze.Core.Features.Operations.Commands;
using Tauchplaetze.Core.Features.Shipping.Commands;
using Tauchplaetze.Core.Features.WaterBodies.Commands;
using Tauchplaetze.Web.CrossCutting.Hosting;

namespace Tauchplaetze.Web.CrossCutting.Database;

internal static class DatabasePreparation
{
    public const string Setting = "Database:PrepareOnStartup";

    public const string AdminsSection = "Accounts:Admins";

    /// <summary>
    /// Migriert die Datenbank, legt fehlende Gewässer und Admins an, importiert fehlende Plätze, ergänzt das Datum der ersten Beschreibung und vermerkt zuletzt den Start der App,
    /// wenn <see cref="Setting"/> gesetzt ist (lokal mit Aspire und in Prod). Ohne Admin in <see cref="AdminsSection"/> fehlt der Autor, und der Import entfällt.
    /// </summary>
    public static async Task PrepareDatabase(this WebApplication app)
    {
        if (!app.Configuration.GetValue<bool>(Setting))
        {
            return;
        }

        var started = TimeProvider.System.GetTimestamp();
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await Prepare(app);
                return;
            }
            catch (Exception ex) when (TimeProvider.System.GetElapsedTime(started) < Patience)
            {
                app.Logger.LogWarning(ex, "Database preparation failed (attempt {Attempt}), retrying in {Delay}", attempt, RetryDelay);
                await Task.Delay(RetryDelay);
            }
        }
    }

    /// <summary>
    /// Beim Deploy startet App Service den Container der Managed Identity neu, der die Tokens ausgibt. Einige Minuten lang scheitert dann die Anmeldung bei der Datenbank
    /// (Deploy vom 27.11.2026: gut 4 Minuten). Die App wartet so lange, statt abzustürzen und einen zweiten Startzyklus auszulösen.
    /// Die Startfrist von App Service (`WEBSITES_CONTAINER_START_TIME_LIMIT`, 10 Minuten, `deploy/modules/webApp.bicep`) liegt darüber.
    /// </summary>
    private static readonly TimeSpan Patience = TimeSpan.FromMinutes(8);

    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(20);

    private static async Task Prepare(WebApplication app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;
        await app.Timed("Migrate", () => services.GetRequiredService<ICommandHandler<MigrateDatabaseCommand, Unit>>().Handle(new MigrateDatabaseCommand()));
        await app.Timed("SeedWaterBodies", () => services.GetRequiredService<ICommandHandler<SeedWaterBodiesCommand, SeedWaterBodiesResult>>().Handle(new SeedWaterBodiesCommand()));
        await app.Timed("SeedShipping", () => services.GetRequiredService<ICommandHandler<SeedShippingFeaturesCommand, SeedShippingFeaturesResult>>().Handle(new SeedShippingFeaturesCommand()));
        await app.Timed("SeedFillingStations", () => services.GetRequiredService<ICommandHandler<SeedFillingStationsCommand, SeedFillingStationsResult>>().Handle(new SeedFillingStationsCommand()));
        await app.Timed("BackfillFillingStationRevisions", () => services.GetRequiredService<ICommandHandler<BackfillFillingStationRevisionsCommand, BackfillFillingStationRevisionsResult>>().Handle(new BackfillFillingStationRevisionsCommand()));

        var admins = app.Configuration.GetSection(AdminsSection).Get<List<AdminAccount>>() ?? [];
        var adminIds = await app.Timed("EnsureAdmins", () => services.GetRequiredService<ICommandHandler<EnsureAdminsCommand, EnsureAdminsResult>>().Handle(new EnsureAdminsCommand(admins)));

        if (adminIds.UserIds is [var editorId, ..])
        {
            await app.Timed("ImportDiveSites", () => services.GetRequiredService<ICommandHandler<ImportDiveSitesCommand, ImportDiveSitesResult>>().Handle(new ImportDiveSitesCommand(editorId)));
        }
        else
        {
            app.Logger.LogWarning("No admin in {Section}. The import of dive sites is skipped.", AdminsSection);
        }

        await app.Timed("BackfillFirstDescribed", () => services.GetRequiredService<ICommandHandler<BackfillFirstDescribedCommand, BackfillFirstDescribedResult>>().Handle(new BackfillFirstDescribedCommand()));
        await RecordAppStart(app, services);
    }

    /// <summary>Der Marker ist nur für die Analyse. Scheitert er, startet die App trotzdem.</summary>
    private static async Task RecordAppStart(WebApplication app, IServiceProvider services)
    {
        try
        {
            await app.Timed("RecordAppStart", () => services.GetRequiredService<ICommandHandler<RecordAppStartCommand, Unit>>().Handle(new RecordAppStartCommand(Extensions.BuildCommit(typeof(Program).Assembly))));
        }
        catch (Exception ex)
        {
            app.Logger.LogWarning(ex, "App start could not be recorded");
        }
    }
}
