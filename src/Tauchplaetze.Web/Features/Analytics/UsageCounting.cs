using Microsoft.AspNetCore.Diagnostics;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Features.Accounts;
using Tauchplaetze.Core.Features.Analytics;
using Tauchplaetze.Core.Features.Analytics.Commands;
using Tauchplaetze.Web.CrossCutting.RateLimiting;

namespace Tauchplaetze.Web.Features.Analytics;

/// <summary>
/// Meldet jede abgeschlossene GET-Anfrage mit HTML und Status 200 oder 404 an den Core (Story 011, `infrastructure.md`, «Analyse»),
/// dazu jede Antwort für die Fehlerquote (Story 012). Eine Exception zählt als 500, ein Abbruch durch den Client nicht.
/// Die erneute Ausführung durch den Exception Handler (`/error`) zählt nicht ein zweites Mal.
/// Steht vor HEAD, Status Pages und Output Cache: So zählen auch Treffer aus dem Cache, und ein 404 zählt mit dem ursprünglichen Pfad.
/// </summary>
internal static class UsageCounting
{
    /// <summary>Scheitert die Zählung dauerhaft, schreibt sie höchstens so oft eine Warnung ins Log.</summary>
    private static readonly TimeSpan WarningInterval = TimeSpan.FromMinutes(1);

    private static long NextWarningAt;

    public static IApplicationBuilder UseUsageCounting(this IApplicationBuilder app) =>
        app.Use(async (context, next) =>
        {
            if (context.Features.Get<IExceptionHandlerFeature>() is not null)
            {
                await next();
                return;
            }

            try
            {
                await next();
            }
            catch (Exception) when (!context.RequestAborted.IsCancellationRequested)
            {
                await Safely(context, () => RecordResponse(context, StatusCodes.Status500InternalServerError));
                throw;
            }

            await Safely(context, () => RecordResponse(context, context.Response.StatusCode));
            if (HttpMethods.IsGet(context.Request.Method) && IsCounted(context.Response))
            {
                await Safely(context, () => RecordPage(context));
            }
        });

    private static bool IsCounted(HttpResponse response) =>
        response.StatusCode is StatusCodes.Status200OK or StatusCodes.Status404NotFound
        && response.ContentType?.StartsWith("text/html", StringComparison.OrdinalIgnoreCase) == true;

    private static Task<Unit> RecordResponse(HttpContext context, int statusCode) =>
        context.RequestServices.GetRequiredService<ICommandHandler<RecordResponseCommand, Unit>>().Handle(new RecordResponseCommand(statusCode), CancellationToken.None);

    private static Task<Unit> RecordPage(HttpContext context)
    {
        var request = context.Request;
        var pageRequest = new PageRequest(
            request.Path.Value ?? "/",
            context.Response.StatusCode,
            request.Headers.UserAgent.ToString(),
            request.Headers.Referer.ToString(),
            request.Query["utm_source"].ToString(),
            request.Host.Host,
            RateLimits.ClientOf(context),
            request.Headers.Accept.Any(value => value?.Contains("text/html", StringComparison.OrdinalIgnoreCase) == true),
            context.User.IsInRole(Roles.Admin));
        return context.RequestServices.GetRequiredService<ICommandHandler<RecordPageRequestCommand, Unit>>()
            .Handle(new RecordPageRequestCommand(pageRequest), CancellationToken.None);
    }

    private static async Task Safely(HttpContext context, Func<Task> count)
    {
        try
        {
            await count();
        }
        catch (Exception ex)
        {
            if (TakeWarningSlot())
            {
                context.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(UsageCounting)).LogWarning(ex, "Page request could not be counted");
            }
        }
    }

    private static bool TakeWarningSlot()
    {
        var now = Environment.TickCount64;
        var next = Interlocked.Read(ref NextWarningAt);
        return now >= next && Interlocked.CompareExchange(ref NextWarningAt, now + (long)WarningInterval.TotalMilliseconds, next) == next;
    }
}
