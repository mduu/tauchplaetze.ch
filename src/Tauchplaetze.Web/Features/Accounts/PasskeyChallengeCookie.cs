namespace Tauchplaetze.Web.Features.Accounts;

/// <summary>Hält den geschützten Zustand einer Passkey-Aufgabe zwischen der Aufgabe und der Antwort des Browsers.</summary>
internal static class PasskeyChallengeCookie
{
    private const string Name = "tauchplaetze.passkey";

    private static CookieOptions Options => new() { HttpOnly = true, Secure = true, SameSite = SameSiteMode.Strict, IsEssential = true, Path = "/" };

    public static void Write(HttpContext context, string state) => context.Response.Cookies.Append(Name, state, Options);

    /// <summary>Liest den Zustand und löscht das Cookie im Browser. Ohne Cookie leer.</summary>
    public static string Take(HttpContext context)
    {
        var state = context.Request.Cookies[Name] ?? "";
        context.Response.Cookies.Delete(Name, Options);
        return state;
    }
}
