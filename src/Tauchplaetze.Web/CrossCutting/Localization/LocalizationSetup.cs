using Microsoft.AspNetCore.Localization;
using Tauchplaetze.Web.Features.Accounts;

namespace Tauchplaetze.Web.CrossCutting.Localization;

internal static class LocalizationSetup
{
    public static IServiceCollection AddPublicLocalization(this IServiceCollection services)
    {
        services.AddLocalization();
        services.Configure<RequestLocalizationOptions>(options =>
        {
            options.DefaultRequestCulture = new RequestCulture(Languages.CultureOf(Languages.Default));
            options.SupportedCultures = [.. Languages.Cultures];
            options.SupportedUICultures = [.. Languages.Cultures];
            options.RequestCultureProviders = [new PathRequestCultureProvider(), new CircuitCultureProvider(), new ClaimRequestCultureProvider()];
        });

        return services;
    }

    /// <summary>
    /// `/` leitet auf die Sprache im Profil der angemeldeten Person weiter, sonst nach `Accept-Language`, sonst nach `/de` (`i18n.md`).
    /// `/{lang}/site/{slug}` führt auf den Platz mit dem Pfad der Sprache (Links in Mails und im CMS).
    /// `/de/prognose` und seine Übersetzungen führen auf die Startseite, sie ist die Prognose (`ux.md`).
    /// </summary>
    public static IEndpointRouteBuilder MapLanguageRedirect(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/", (HttpRequest request) =>
            Results.Redirect($"/{ProfileLanguage(request.HttpContext) ?? Languages.FromAcceptLanguage(request.GetTypedHeaders().AcceptLanguage ?? [])}"));

        endpoints.MapGet("/{lang}/site/{slug}", (string lang, string slug) =>
            Languages.IsSupported(lang) ? Results.Redirect(PublicRoutes.DiveSite(lang, slug), permanent: true) : Results.NotFound());

        foreach (var (language, forecast) in PublicRoutes.Forecast)
        {
            endpoints.MapGet($"/{language}/{forecast}", (HttpRequest request) => Results.Redirect($"/{language}{request.QueryString}", permanent: true));
        }

        return endpoints;
    }

    private static string? ProfileLanguage(HttpContext context) =>
        AccountCookie.Culture(context.User) is { } language && Languages.IsSupported(language) ? language : null;
}
