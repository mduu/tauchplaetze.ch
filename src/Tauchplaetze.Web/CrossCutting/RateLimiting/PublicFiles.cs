using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using Tauchplaetze.Web.CrossCutting.Hosting;

namespace Tauchplaetze.Web.CrossCutting.RateLimiting;

/// <summary>Grenzen für die Auslieferung von Fotos, Bildern für Instagram und Höhenrastern (`Media:Delivery`, `infrastructure.md`, «Fotos und 3D»).</summary>
internal class PublicFileOptions
{
    public const string Section = "Media:Delivery";

    /// <summary>Dateien pro Minute und Client im Dauerbetrieb.</summary>
    public int PerMinute { get; set; } = 120;

    /// <summary>So viele Dateien darf ein Client auf einmal holen, bevor <see cref="PerMinute"/> greift.</summary>
    public int Burst { get; set; } = 300;

    /// <summary>Bilder für Instagram pro Stunde und Client.</summary>
    public int SocialPerHour { get; set; } = 20;

    /// <summary>Höchstens so viele GB pro Tag (UTC) über alle Clients, danach 503 bis Mitternacht. 0 schaltet die Grenze aus.</summary>
    public double DailyBudgetGb { get; set; } = 2;
}

/// <summary>
/// Schutz vor Kosten durch Egress: pro Client ein Limit nach Anzahl, dazu ein Tagesbudget für alle zusammen.
/// Die Datenmenge pro Client und über die ganze App begrenzt <see cref="Egress"/>. Der Storage kann das nicht, darum liefert die App die Dateien aus.
/// </summary>
internal static class PublicFiles
{
    public const string RateLimitPolicy = "public-files";

    public const string SocialRateLimitPolicy = "social-files";

    /// <summary>Der Inhalt ändert sich nie: Eine neue Datei bekommt einen neuen Namen.</summary>
    public const string Immutable = "public, max-age=31536000, immutable";

    public static IServiceCollection AddPublicFiles(this IServiceCollection services, IConfiguration configuration) =>
        services.Configure<PublicFileOptions>(configuration.GetSection(PublicFileOptions.Section))
            .AddSingleton<PublicFileBudget>();

    public static void AddRateLimitPolicy(RateLimiterOptions options)
    {
        options.AddPolicy(SocialRateLimitPolicy, context =>
            RateLimitPartition.GetFixedWindowLimiter($"social:{RateLimits.ClientOf(context)}", _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = Settings(context).SocialPerHour,
                Window = TimeSpan.FromHours(1),
                QueueLimit = 0,
            }));
        options.AddPolicy(RateLimitPolicy, context =>
            RateLimitPartition.GetTokenBucketLimiter($"file:{RateLimits.ClientOf(context)}", _ => new TokenBucketRateLimiterOptions
            {
                TokenLimit = Settings(context).Burst,
                TokensPerPeriod = Settings(context).PerMinute,
                ReplenishmentPeriod = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true,
            }));
    }

    public static bool Handles(HttpContext context) =>
        context.GetEndpoint()?.Metadata.GetMetadata<EnableRateLimitingAttribute>()?.PolicyName is RateLimitPolicy or SocialRateLimitPolicy;

    public static void Reject(HttpContext context)
    {
        WithoutStatusPage(context);
        context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        context.Response.Headers.RetryAfter = "60";
    }

    /// <summary>
    /// Liefert die Datei aus <paramref name="load"/> aus. Ist das Tagesbudget aufgebraucht, 503, ohne die Datei aus dem Storage zu lesen.
    /// Ein HEAD zählt nicht: Es sendet keinen Inhalt. <paramref name="daily"/> false nimmt die Datei vom Tagesbudget aus.
    /// </summary>
    public static async Task<IResult> Deliver(HttpContext context, Func<Task<(byte[] Content, string ContentType)?>> load, string cacheControl, bool daily = true)
    {
        WithoutStatusPage(context);
        var budget = context.RequestServices.GetRequiredService<PublicFileBudget>();
        if (daily && !budget.HasRoom())
        {
            context.Response.Headers.RetryAfter = "3600";
            return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        if (await load() is not { } file)
        {
            return Results.NotFound();
        }

        if (daily && !HeadRequests.IsHead(context))
        {
            budget.Charge(file.Content.Length);
        }

        context.Response.Headers.CacheControl = cacheControl;
        return Results.File(file.Content, file.ContentType);
    }

    private static PublicFileOptions Settings(HttpContext context) => context.RequestServices.GetRequiredService<IOptions<PublicFileOptions>>().Value;

    /// <summary>Ein Fehler bleibt eine leere Antwort. Die Seite «nicht gefunden» wäre für ein Bild nutzlos und selbst wieder Egress.</summary>
    private static void WithoutStatusPage(HttpContext context) => context.Features.Get<IStatusCodePagesFeature>()?.Enabled = false;
}

/// <summary>Tagesbudget der Fotos und Höhenraster, kleiner als das der ganzen App (<see cref="EgressBudget"/>): Eine Flut auf Fotos lässt die Seiten stehen.</summary>
internal sealed class PublicFileBudget(IOptions<PublicFileOptions> options, TimeProvider time, ILogger<PublicFileBudget> logger)
    : DailyByteBudget("public files", options.Value.DailyBudgetGb, time, logger);
