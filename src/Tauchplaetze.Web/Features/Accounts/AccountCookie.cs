using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Features.Accounts;
using Tauchplaetze.Core.Features.Accounts.Queries;
using Tauchplaetze.Web.CrossCutting.Localization;

namespace Tauchplaetze.Web.Features.Accounts;

/// <summary>Das Cookie der Anmeldung. Der Core prüft Passwort und Sperre, die Web-App schreibt nur das Cookie.</summary>
internal static class AccountCookie
{
    public const string CultureClaim = "culture";

    public static IServiceCollection AddAccountCookie(this IServiceCollection services)
    {
        services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options =>
            {
                options.Cookie.Name = "tauchplaetze.auth";
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                options.ExpireTimeSpan = TimeSpan.FromDays(14);
                options.SlidingExpiration = true;
                options.Events.OnRedirectToLogin = context =>
                {
                    context.Response.Redirect($"{AccountPaths.SignIn(LanguageOf(context.HttpContext))}?returnUrl={Uri.EscapeDataString(context.Request.Path + context.Request.QueryString)}");
                    return Task.CompletedTask;
                };
                options.Events.OnValidatePrincipal = Revalidate;
                options.Events.OnRedirectToAccessDenied = context =>
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    return Task.CompletedTask;
                };
            });
        services.AddAuthorization();
        services.AddCascadingAuthenticationState();
        return services;
    }

    /// <summary>So lange gilt ein geprüftes Cookie, bevor es wieder gegen die Datenbank geprüft wird.</summary>
    public static readonly TimeSpan RevalidateAfter = TimeSpan.FromMinutes(5);

    /// <summary>Die Anmeldung lief mit Passkey. Admin und Moderation mit Passkey brauchen das (`cms.md`, «Passkeys»).</summary>
    private const string PasskeyClaim = "passkey";

    private const string ValidatedAt = "validated";

    public static Task SignIn(HttpContext context, SignedInAccount account) =>
        context.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, Principal(account), new AuthenticationProperties { IsPersistent = true });

    /// <summary>
    /// Das Cookie trägt Id und Rollen bis zu 14 Tage. Wird ein Konto gelöscht, neu angelegt (neue Id), gesperrt oder bekommt es andere Rollen,
    /// stimmt das Cookie nicht mehr mit der Datenbank überein. Darum prüft es sich alle <see cref="RevalidateAfter"/> gegen den Core.
    /// </summary>
    private static async Task Revalidate(CookieValidatePrincipalContext context)
    {
        var now = context.HttpContext.RequestServices.GetRequiredService<TimeProvider>().GetUtcNow();
        if (context.Properties.Items.TryGetValue(ValidatedAt, out var at) && DateTimeOffset.TryParse(at, CultureInfo.InvariantCulture, out var validated) && now - validated < RevalidateAfter)
        {
            return;
        }

        var signedIn = context.HttpContext.RequestServices.GetRequiredService<IQueryHandler<GetSignedInAccountQuery, SignedInAccount?>>();
        var account = await CurrentAccount(context.Principal!, signedIn, context.HttpContext.RequestAborted);
        if (account is null)
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return;
        }

        context.ReplacePrincipal(Principal(account));
        context.Properties.Items[ValidatedAt] = now.ToString("O", CultureInfo.InvariantCulture);
        context.ShouldRenew = true;
    }

    /// <summary>Das Konto, wenn die Anmeldung noch gilt. null: Sie ist zu beenden.</summary>
    public static async Task<SignedInAccount?> CurrentAccount(ClaimsPrincipal user, IQueryHandler<GetSignedInAccountQuery, SignedInAccount?> signedIn, CancellationToken ct) =>
        UserId(user) is { } id ? await signedIn.Handle(new GetSignedInAccountQuery(id, WithPasskey(user)), ct) : null;

    private static ClaimsPrincipal Principal(SignedInAccount account)
    {
        Claim[] claims =
        [
            new(ClaimTypes.NameIdentifier, account.UserId),
            new(ClaimTypes.Name, account.DisplayName),
            new(CultureClaim, account.Culture),
            .. account.Roles.Select(role => new Claim(ClaimTypes.Role, role)),
            .. account.WithPasskey ? [new Claim(PasskeyClaim, "true")] : Array.Empty<Claim>(),
        ];
        return new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));
    }

    public static string? UserId(ClaimsPrincipal user) => user.FindFirstValue(ClaimTypes.NameIdentifier);

    public static bool WithPasskey(ClaimsPrincipal user) => user.HasClaim(PasskeyClaim, "true");

    /// <summary>Sprache aus dem Profil der angemeldeten Person. null: nicht angemeldet.</summary>
    public static string? Culture(ClaimsPrincipal user) => user.FindFirstValue(CultureClaim);

    /// <summary>Schreibt das Cookie mit einer anderen Sprache neu. Name und Rollen bleiben.</summary>
    public static Task ChangeCulture(HttpContext context, string language) =>
        SignIn(context, new SignedInAccount(
            UserId(context.User)!,
            context.User.FindFirstValue(ClaimTypes.Name) ?? "",
            language,
            [.. context.User.FindAll(ClaimTypes.Role).Select(role => role.Value)],
            WithPasskey(context.User)));

    /// <summary>
    /// Nur lokale Pfade als Ziel nach der Anmeldung oder dem Sprachwechsel. Ein fremder Host wäre eine offene Weiterleitung.
    /// Browser entfernen Steuerzeichen aus der Adresse: `/\t/host` würde zu `//host`.
    /// </summary>
    public static string SafeReturnUrl(string? returnUrl, string fallback) =>
        returnUrl is { Length: > 1 } && returnUrl[0] == '/' && returnUrl[1] != '/' && returnUrl[1] != '\\' && !returnUrl.Any(char.IsControl) ? returnUrl : fallback;

    private static string LanguageOf(HttpContext context)
    {
        var first = context.Request.Path.Value?.Split('/', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        return Languages.IsSupported(first) ? first! : Languages.Default;
    }
}

/// <summary>Pfade der Konto-Seiten. Das Segment `account` ist in allen Sprachen gleich: Die Seiten haben `noindex`.</summary>
internal static class AccountPaths
{
    public static string SignIn(string language) => $"/{language}/account/sign-in";

    public static string Register(string language) => $"/{language}/account/register";

    public static string Forgot(string language) => $"/{language}/account/forgot-password";

    public static string Profile(string language) => $"/{language}/account/profile";

    public static string MyData(string language) => $"/{language}/account/my-data";

    public static string Passkeys(string language) => $"/{language}/account/passkeys";

    /// <summary>Aufgabe für einen neuen Passkey (POST).</summary>
    public static string PasskeyCreationOptions(string language) => $"/{language}/account/passkeys/options";

    /// <summary>Aufgabe für die Anmeldung mit Passkey (POST).</summary>
    public static string PasskeySignInOptions(string language) => $"/{language}/account/sign-in/passkey-options";

    public static string Proposals(string language) => $"/{language}/account/proposals";

    public static string Delete(string language) => $"/{language}/account/delete";

    public static string SignOut(string language) => $"/{language}/account/sign-out";

    /// <summary>Wechselt auf die Sprache und merkt sie sich im Profil. Danach weiter auf <paramref name="returnUrl"/>.</summary>
    public static string Language(string language, string returnUrl) => $"/{language}/account/language?returnUrl={Uri.EscapeDataString(returnUrl)}";

    public static string ConfirmTemplate(string language) => $"/{language}/account/confirm?user={{user}}&token={{token}}";

    public static string ResetTemplate(string language) => $"/{language}/account/reset-password?user={{user}}&token={{token}}";
}
