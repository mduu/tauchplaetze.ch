using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Tauchplaetze.Core.Data.Entities;
using Tauchplaetze.Core.Features.Shipping;
using Tauchplaetze.Core.Features.Susv;
using Tauchplaetze.Core.Features.DiveSites;
using Tauchplaetze.Core.Features.Editorial;
using Tauchplaetze.Core.Features.FillingStations;
using Tauchplaetze.Core.Features.Forecasts;
using Tauchplaetze.Core.Features.WaterBodies;

namespace Tauchplaetze.Core.Data;

internal class TauchplaetzeDbContext(DbContextOptions<TauchplaetzeDbContext> options)
    : IdentityDbContext<User, IdentityRole, string>(options)
{
    public DbSet<WaterBody> WaterBodies => Set<WaterBody>();

    public DbSet<DiveSite> DiveSites => Set<DiveSite>();

    public DbSet<DiveSiteTranslation> DiveSiteTranslations => Set<DiveSiteTranslation>();

    public DbSet<DiveSiteEntryPoint> DiveSiteEntryPoints => Set<DiveSiteEntryPoint>();

    public DbSet<DiveSiteNotice> DiveSiteNotices => Set<DiveSiteNotice>();

    public DbSet<DiveSiteRevision> DiveSiteRevisions => Set<DiveSiteRevision>();

    public DbSet<SlugRedirect> SlugRedirects => Set<SlugRedirect>();

    public DbSet<DailyForecast> DailyForecasts => Set<DailyForecast>();

    public DbSet<ForecastRun> ForecastRuns => Set<ForecastRun>();

    public DbSet<WaterBodyDailyIndex> WaterBodyDailyIndexes => Set<WaterBodyDailyIndex>();

    public DbSet<SiteWeatherOutlook> SiteWeatherOutlooks => Set<SiteWeatherOutlook>();

    public DbSet<MediaItem> MediaItems => Set<MediaItem>();

    public DbSet<WaterBodyHydroStation> WaterBodyHydroStations => Set<WaterBodyHydroStation>();

    public DbSet<HydroHour> HydroHours => Set<HydroHour>();

    public DbSet<HydroReading> HydroReadings => Set<HydroReading>();

    public DbSet<LakeLevelReading> LakeLevelReadings => Set<LakeLevelReading>();

    public DbSet<Report> Reports => Set<Report>();

    public DbSet<MachineTranslation> MachineTranslations => Set<MachineTranslation>();

    public DbSet<SusvEntry> SusvEntries => Set<SusvEntry>();

    public DbSet<ShippingFeature> ShippingFeatures => Set<ShippingFeature>();

    public DbSet<SiteTerrain> SiteTerrains => Set<SiteTerrain>();

    public DbSet<JobRun> JobRuns => Set<JobRun>();

    public DbSet<SocialPost> SocialPosts => Set<SocialPost>();

    public DbSet<UsageDay> UsageDays => Set<UsageDay>();

    public DbSet<UsagePage> UsagePages => Set<UsagePage>();

    public DbSet<UsageSource> UsageSources => Set<UsageSource>();

    public DbSet<UsageDevice> UsageDevices => Set<UsageDevice>();

    public DbSet<UsageBot> UsageBots => Set<UsageBot>();

    public DbSet<UsageNotFound> UsageNotFound => Set<UsageNotFound>();

    public DbSet<UsageMinute> UsageMinutes => Set<UsageMinute>();

    public DbSet<UsageHour> UsageHours => Set<UsageHour>();

    public DbSet<UsageHourSource> UsageHourSources => Set<UsageHourSource>();

    public DbSet<AppStart> AppStarts => Set<AppStart>();

    public DbSet<FillingStation> FillingStations => Set<FillingStation>();

    public DbSet<FillingStationRevision> FillingStationRevisions => Set<FillingStationRevision>();


    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(TauchplaetzeDbContext).Assembly);
    }

    /// <remarks>Enums stehen als Text in der Datenbank. So bleibt eine Row lesbar, auch wenn sich die Reihenfolge der Werte ändert (`datastructure.md`).</remarks>
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<WaterBodyType>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<DiveSiteStatus>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<DiveSiteAccess>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<RevisionStatus>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<ProfileSource>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<VisibilityIndicator>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<ClaritySource>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<AlgaeLevel>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<CurrentLevel>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<ForecastRunStatus>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<HydroStationRole>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<EntryPointKind>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<NoticeKind>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<SusvTopic>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<SusvReviewStatus>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<ShippingFeatureKind>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<ShippingSource>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<FillingStationOperator>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<FillingStationAccess>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<FillingStationStatus>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<RevisionOrigin>().HaveConversion<string>().HaveMaxLength(20);
        configurationBuilder.Properties<FillingGas>().HaveConversion<string>().HaveMaxLength(20);
    }
}
