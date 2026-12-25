using Microsoft.AspNetCore.Components.Authorization;
using MudBlazor.Services;
using Tauchplaetze.Core;
using Tauchplaetze.Core.Features.Forecasts;
using Tauchplaetze.Core.Features.Forecasts.Sources.Bathymetry;
using Tauchplaetze.Web.Components;
using Tauchplaetze.Web.CrossCutting.Caching;
using Tauchplaetze.Web.CrossCutting.Database;
using Tauchplaetze.Web.CrossCutting.Health;
using Tauchplaetze.Web.CrossCutting.Hosting;
using Tauchplaetze.Web.CrossCutting.Jobs;
using Tauchplaetze.Web.CrossCutting.Localization;
using Tauchplaetze.Web.CrossCutting.RateLimiting;
using Tauchplaetze.Web.CrossCutting.Security;
using Tauchplaetze.Web.Features.About;
using Tauchplaetze.Web.Features.Accounts;
using Tauchplaetze.Web.Features.Analytics;
using Tauchplaetze.Web.Features.FillingStations;
using Tauchplaetze.Web.Features.Forecasts;
using Tauchplaetze.Web.Features.IndexNow;
using Tauchplaetze.Web.Features.Social;
using Tauchplaetze.Web.Features.Mail;
using Tauchplaetze.Web.Features.Media;
using Tauchplaetze.Web.Features.Partner;
using Tauchplaetze.Web.Features.Platform;
using Tauchplaetze.Web.Features.Susv;
using Tauchplaetze.Web.Features.DiveSites;
using Tauchplaetze.Web.Features.Terrain;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.AddTauchplaetzeCore();

builder.Services.AddPublicLocalization();
builder.Services.AddAccountCookie();
builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddScoped<AuthenticationStateProvider, CircuitAuthentication>();
builder.Services.AddMudServices();
builder.Services.AddMemoryCache();
builder.Services.Configure<BathymetryOptions>(options =>
    options.Directory = builder.Environment.WebRootPath is { } webRoot ? Path.Combine(webRoot, "bathymetry") : null);
builder.Services.Configure<ForecastSchedule>(builder.Configuration.GetSection(ForecastSchedule.Section));
builder.Services.Configure<JobOptions>(builder.Configuration.GetSection(JobOptions.Section));
builder.Services.AddSingleton<StartupGrace>();
builder.Services.AddSingleton<JobRunner>();
builder.Services.AddHostedService<ForecastWorker>();
builder.Services.AddHostedService<DischargeWorker>();
builder.Services.AddHostedService<LakeLevelWorker>();
builder.Services.AddHostedService<SusvWorker>();
builder.Services.AddSingleton<SusvTranslationQueue>();
builder.Services.AddHostedService<SusvTranslationWorker>();
builder.Services.AddHostedService<MediaPurgeWorker>();
builder.Services.AddSingleton<InstagramWorker>();
builder.Services.AddHostedService(services => services.GetRequiredService<InstagramWorker>());
builder.Services.AddHostedService<UnconfirmedAccountsWorker>();
builder.Services.AddHostedService<MailQueueWorker>();
builder.Services.AddHostedService<DeadLetterMonitorWorker>();
builder.Services.AddHostedService<IndexNowWorker>();
builder.Services.AddHostedService<TerrainWorker>();
builder.Services.AddHostedService<UsageFlushWorker>();
builder.Services.Configure<OperatorOptions>(builder.Configuration.GetSection(OperatorOptions.Section));
builder.Services.Configure<PartnerOptions>(builder.Configuration.GetSection(PartnerOptions.Section));
builder.Services.AddRateLimits(builder.Configuration);
builder.Services.AddPublicFiles(builder.Configuration);
builder.Services.AddEgressLimits(builder.Configuration);
builder.Services.AddPublicPageCache();
builder.Services.AddSecurityHeaders();
builder.Services.AddCompression();
builder.Services.AddSingleton<FormBotTrap>();
builder.Services.AddScoped<SusvReviewSignal>();
builder.Services.AddHostRedirects(builder.Configuration);
ReadinessCheck.Register(builder.Services);

var app = builder.Build();
app.LogPhase("HostBuilt");
app.LogWhenReady();

await app.PrepareDatabase();
app.LogPhase("DatabasePrepared");

if (app.Configuration.GetSection(OperatorOptions.Section).Get<OperatorOptions>() is not { IsComplete: true })
{
    app.Logger.LogWarning("Operator name or address in {Section} is missing. The legal notice shows a placeholder.", OperatorOptions.Section);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseHostRedirects();
app.UseUsageCounting();
app.UseEgressCounting();
app.UseHeadAsGet();
app.UseRouting();
app.UseSecurityHeaders();
app.UseResponseCompression();
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseRequestLocalization();
app.UseEgressLimits();
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseAuthorization();
app.UseOutputCache();
app.UseRateLimiter();
app.UseAntiforgery();

app.MapStaticAssets();
app.MapLanguageRedirect();
app.MapRobotsTxt();
app.MapSitemap();
app.MapIndexNowKey();
app.MapLlmsTxt();
app.MapAccountEndpoints();
app.MapMediaEndpoints();
app.MapTerrainEndpoints();
app.MapContentEndpoints();
app.MapRecentSitesEndpoints();
app.MapStationContactEndpoints();
app.MapMovedPages();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode(options => options.ContentSecurityFrameAncestorsPolicy = null);
app.MapDefaultEndpoints();
ReadinessCheck.Map(app);
ForecastRunEndpoint.Map(app);

app.Run();

/// <summary>Einstieg der Web-App. Öffentlich für die Integration Tests (`WebApplicationFactory`).</summary>
public partial class Program;
