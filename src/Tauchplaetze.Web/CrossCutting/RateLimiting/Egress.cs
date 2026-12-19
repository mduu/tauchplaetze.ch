using System.Globalization;
using System.Net;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Localization;
using Tauchplaetze.Core.Features.Accounts;
using Tauchplaetze.Web.CrossCutting.Health;
using Tauchplaetze.Web.Localization;

namespace Tauchplaetze.Web.CrossCutting.RateLimiting;

/// <summary>Grenzen für alles, was die App sendet (`Egress`, `infrastructure.md`, «Egress der App»).</summary>
internal class EgressOptions
{
    public const string Section = "Egress";

    /// <summary>So viele MB darf ein Client auf einmal holen, bevor <see cref="ClientMbPerMinute"/> greift.</summary>
    public double ClientBurstMb { get; set; } = 150;

    public double ClientMbPerMinute { get; set; } = 2;

    /// <summary>Höchstens so viele GB pro Tag (UTC) über alle Clients, danach 503 bis Mitternacht. 0 schaltet die Grenze aus.</summary>
    public double DailyBudgetGb { get; set; } = 3;
}

/// <summary>
/// Schutz vor Kosten durch Egress für jede Antwort: Seiten, auch aus dem Output Cache, statische Dateien, Fotos und Endpoints.
/// <see cref="UseEgressCounting"/> zählt ganz aussen, nach der Kompression. <see cref="UseEgressLimits"/> weist ab, sobald das Konto bekannt ist und vor dem Output Cache.
/// </summary>
internal static class Egress
{
    /// <summary>Zuschlag pro Antwort für Header, die der Zähler nicht sieht. Sonst wäre eine Flut kleiner Antworten gratis.</summary>
    private const int HeaderBytes = 1024;

    /// <summary>Ohne diese Antworten startet App Service die App neu, und der Deploy scheitert.</summary>
    private static readonly PathString[] HealthPaths = ["/alive", "/health", ReadinessCheck.Path, ForecastRunEndpoint.Path];

    /// <summary>Der Client einer zugelassenen Anfrage, <c>null</c> bei einem Admin.</summary>
    private static readonly object AdmittedKey = new();

    public static IServiceCollection AddEgressLimits(this IServiceCollection services, IConfiguration configuration) =>
        services.Configure<EgressOptions>(configuration.GetSection(EgressOptions.Section))
            .AddSingleton<EgressBudget>()
            .AddSingleton<ClientByteBudget>();

    public static IApplicationBuilder UseEgressCounting(this IApplicationBuilder app) =>
        app.Use(async (context, next) =>
        {
            var original = context.Features.GetRequiredFeature<IHttpResponseBodyFeature>();
            var counter = new ResponseByteCounter(original);
            context.Features.Set<IHttpResponseBodyFeature>(counter);
            try
            {
                await next(context);
            }
            finally
            {
                context.Features.Set(original);
                Charge(context, counter.Sent + HeaderBytes);
            }
        });

    public static IApplicationBuilder UseEgressLimits(this IApplicationBuilder app) =>
        app.Use(async (context, next) =>
        {
            if (HealthPaths.Contains(context.Request.Path))
            {
                await next(context);
                return;
            }

            if (context.User.IsInRole(Roles.Admin))
            {
                context.Items[AdmittedKey] = null;
                await next(context);
                return;
            }

            if (!context.RequestServices.GetRequiredService<EgressBudget>().HasRoom())
            {
                await Refuse(context, StatusCodes.Status503ServiceUnavailable, "3600", "Daily");
                return;
            }

            var client = RateLimits.ClientOf(context);
            if (!context.RequestServices.GetRequiredService<ClientByteBudget>().TryReserve(client))
            {
                await Refuse(context, StatusCodes.Status429TooManyRequests, "60", "Client");
                return;
            }

            context.Items[AdmittedKey] = client;
            await next(context);
        });

    /// <summary>Bucht nur zugelassene Anfragen. Zählten auch Absagen und Health Checks, könnte ein gesperrter Client das Tagesbudget aller aufbrauchen.</summary>
    private static void Charge(HttpContext context, long bytes)
    {
        if (!context.Items.Remove(AdmittedKey, out var admitted))
        {
            return;
        }

        context.RequestServices.GetRequiredService<EgressBudget>().Charge(bytes);
        if (admitted is string client)
        {
            context.RequestServices.GetRequiredService<ClientByteBudget>().Settle(client, bytes);
        }
    }

    /// <summary>Eine winzige Seite für Menschen, sonst nur der Status: Auch die Absage ist Egress.</summary>
    private static Task Refuse(HttpContext context, int statusCode, string retryAfter, string reason)
    {
        context.Response.StatusCode = statusCode;
        context.Response.Headers.RetryAfter = retryAfter;
        context.Response.Headers.CacheControl = "no-store";
        if (!context.Request.Headers.Accept.Any(value => value?.Contains("text/html", StringComparison.OrdinalIgnoreCase) == true))
        {
            return Task.CompletedTask;
        }

        var text = context.RequestServices.GetRequiredService<IStringLocalizer<SharedStrings>>();
        var title = WebUtility.HtmlEncode(text[$"Limit_{reason}_Title"]);
        context.Response.ContentType = "text/html; charset=utf-8";
        return context.Response.WriteAsync($"""
            <!DOCTYPE html>
            <html lang="{CultureInfo.CurrentUICulture.TwoLetterISOLanguageName}"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width"><title>{title}</title></head>
            <body style="margin:20vh auto;max-width:32rem;padding:0 24px;background:#071417;color:#e3f0f2;font:18px/1.5 system-ui,sans-serif"><h1>{title}</h1><p>{WebUtility.HtmlEncode(text[$"Limit_{reason}_Text"])}</p></body></html>
            """, context.RequestAborted);
    }
}
