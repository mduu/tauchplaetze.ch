using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Options;
using Tauchplaetze.Core.CrossCutting.Caching;
using Tauchplaetze.Web.Features.Forecasts;

namespace Tauchplaetze.Web.CrossCutting.Caching;

/// <summary>
/// Output Cache der öffentlichen Seiten für Besucher ohne Anmeldung. Eine Seite gilt höchstens <see cref="PublicCacheOptions.Minutes"/>
/// und nie über Mitternacht (Schweizer Zeit) hinaus, weil «heute» und die Linie «jetzt» sonst falsch wären.
/// Commands leeren den Cache (<see cref="CommandCacheEviction"/>, über <see cref="OutputCacheEviction"/>). Nur für Seiten ohne Formular mit POST.
/// </summary>
internal static class PublicPageCache
{
    public const string Policy = "public-page";

    /// <summary>Alle Seiten im Cache.</summary>
    public const string AllPages = PublicCacheTags.All;

    /// <summary>Seiten mit Messwerten des Abfluss-Jobs.</summary>
    public const string DischargePages = PublicCacheTags.Discharge;

    /// <summary>Seiten mit dem Pegel einer Seestation.</summary>
    public const string LakeLevelPages = PublicCacheTags.LakeLevel;

    public static IServiceCollection AddPublicPageCache(this IServiceCollection services) =>
        services.AddSingleton<IPublicCache, OutputCacheEviction>()
            .AddOutputCache(options => options.AddPolicy(Policy, policy => policy
                .AddPolicy<ExpireBeforeMidnight>()
                .AddPolicy<WithoutAntiforgeryCookie>()
                .Tag(AllPages)
                .VaryByValue(context => new KeyValuePair<string, string>("area", context.Request.Cookies[RememberedArea.CookieName] ?? ""))
                .VaryByValue(context => new KeyValuePair<string, string>("enhanced", IsEnhancedNavigation(context.Request) ? "1" : "0"))));

    /// <summary>Markiert die Seite der laufenden Anfrage, damit ein Command sie gezielt aus dem Cache nimmt.</summary>
    public static void Tag(HttpContext? context, string tag) =>
        context?.Features.Get<IOutputCacheFeature>()?.Context.Tags.Add(tag);

    private static bool IsEnhancedNavigation(HttpRequest request) =>
        request.Headers.Accept.Any(value => value?.Contains("blazor-enhanced-nav=on", StringComparison.Ordinal) == true);

    private sealed class ExpireBeforeMidnight(IOptions<PublicCacheOptions> options, TimeProvider time) : IOutputCachePolicy
    {
        public ValueTask CacheRequestAsync(OutputCacheContext context, CancellationToken cancellation)
        {
            if (options.Value.Minutes <= 0)
            {
                context.EnableOutputCaching = false;
                return ValueTask.CompletedTask;
            }

            context.ResponseExpirationTimeSpan = PublicCacheOptions.Lifetime(time.GetUtcNow(), TimeSpan.FromMinutes(options.Value.Minutes));
            return ValueTask.CompletedTask;
        }

        public ValueTask ServeFromCacheAsync(OutputCacheContext context, CancellationToken cancellation) => ValueTask.CompletedTask;

        public ValueTask ServeResponseAsync(OutputCacheContext context, CancellationToken cancellation) => ValueTask.CompletedTask;
    }

    /// <summary>
    /// Blazor setzt bei jeder Seite ohne Cookie das Antiforgery-Cookie. Eine Antwort mit Cookie speichert der Output Cache nie,
    /// Bots ohne Cookies füllten ihn so nie. Die Seiten im Cache haben kein Formular mit POST und brauchen das Cookie nicht.
    /// Andere Cookies (z.B. <see cref="RememberedArea.CookieName"/>) verhindern das Speichern weiterhin.
    /// </summary>
    private sealed class WithoutAntiforgeryCookie(IOptions<AntiforgeryOptions> antiforgery) : IOutputCachePolicy
    {
        public ValueTask CacheRequestAsync(OutputCacheContext context, CancellationToken cancellation)
        {
            if (context.EnableOutputCaching && context.AllowCacheStorage)
            {
                var response = context.HttpContext.Response;
                response.OnStarting(() =>
                {
                    RemoveCookie(response, $"{antiforgery.Value.Cookie.Name}=");
                    return Task.CompletedTask;
                });
            }

            return ValueTask.CompletedTask;
        }

        public ValueTask ServeFromCacheAsync(OutputCacheContext context, CancellationToken cancellation) => ValueTask.CompletedTask;

        public ValueTask ServeResponseAsync(OutputCacheContext context, CancellationToken cancellation) => ValueTask.CompletedTask;

        private static void RemoveCookie(HttpResponse response, string prefix) =>
            response.Headers.SetCookie = response.Headers.SetCookie.Where(cookie => cookie?.StartsWith(prefix, StringComparison.Ordinal) != true).ToArray();
    }
}

/// <summary>Leert den Output Cache, wenn ein Command öffentliche Seiten ändert. Der Core leert vorher den Daten-Cache.</summary>
internal sealed class OutputCacheEviction(IOutputCacheStore store) : IPublicCache
{
    public Task Evict(string tag, CancellationToken ct) => store.EvictByTagAsync(tag, ct).AsTask();
}
