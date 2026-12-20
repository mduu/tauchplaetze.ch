namespace Tauchplaetze.Web.CrossCutting.Security;

/// <summary>Security-Header für jede Antwort (Security-Review, 20.10.2026).</summary>
internal static class SecurityHeaders
{
    public const string PermissionsPolicy = "geolocation=(self), camera=(), microphone=(), payment=(), usb=()";

    /// <remarks>Antiforgery setzt sonst ein zweites `X-Frame-Options: SAMEORIGIN`. Blazor setzt keine eigene CSP (`ContentSecurityFrameAncestorsPolicy = null` in `Program.cs`).</remarks>
    public static IServiceCollection AddSecurityHeaders(this IServiceCollection services) =>
        services.AddHsts(options => options.MaxAge = TimeSpan.FromDays(365))
            .AddAntiforgery(options => options.SuppressXFrameOptionsHeader = true)
            .AddSingleton<ContentSecurityPolicy>();

    public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder app)
    {
        var contentSecurityPolicy = app.ApplicationServices.GetRequiredService<ContentSecurityPolicy>();
        return app.Use((context, next) =>
        {
            var headers = context.Response.Headers;
            headers.XContentTypeOptions = "nosniff";
            headers.XFrameOptions = "DENY";
            headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
            headers.ContentSecurityPolicy = contentSecurityPolicy.Header;
            headers["Permissions-Policy"] = PermissionsPolicy;
            return next(context);
        });
    }
}
