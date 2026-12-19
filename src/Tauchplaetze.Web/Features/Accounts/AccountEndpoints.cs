using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication.Cookies;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Features.Accounts;
using Tauchplaetze.Core.Features.Accounts.Commands;
using Tauchplaetze.Core.Features.Accounts.Queries;
using Tauchplaetze.Web.CrossCutting.Localization;

namespace Tauchplaetze.Web.Features.Accounts;

internal static class AccountEndpoints
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    /// <remarks>
    /// Der Sprachwechsel ist ein GET mit Seiteneffekt, weil er ein Link im Kopf jeder Seite ist (Entscheid Marc, 03.12.2026).
    /// Eine fremde Seite kann ihn auslösen, ändert damit aber nur die Sprache der eigenen Person.
    /// </remarks>
    public static IEndpointRouteBuilder MapAccountEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/{lang}/account/sign-out", async (string lang, HttpContext context, IAntiforgery antiforgery) =>
        {
            if (!await antiforgery.IsRequestValidAsync(context))
            {
                return Results.BadRequest();
            }

            await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Results.Redirect($"/{(Languages.IsSupported(lang) ? lang : Languages.Default)}");
        });

        endpoints.MapGet("/{lang}/account/language", async (string lang, string? returnUrl, HttpContext context, ICommandHandler<SetPreferredCultureCommand, Unit> setCulture) =>
        {
            if (!Languages.IsSupported(lang))
            {
                return Results.NotFound();
            }

            if (AccountCookie.UserId(context.User) is { } userId && AccountCookie.Culture(context.User) != lang)
            {
                await setCulture.Handle(new SetPreferredCultureCommand(userId, lang), context.RequestAborted);
                await AccountCookie.ChangeCulture(context, lang);
            }

            return Results.Redirect(AccountCookie.SafeReturnUrl(returnUrl, $"/{lang}"));
        });

        endpoints.MapGet("/{lang}/account/my-data.json", async (HttpContext context, IQueryHandler<GetPersonalDataQuery, PersonalData?> personalData) =>
        {
            var data = await personalData.Handle(new GetPersonalDataQuery(AccountCookie.UserId(context.User)!), context.RequestAborted);
            return data is null
                ? Results.NotFound()
                : Results.File(JsonSerializer.SerializeToUtf8Bytes(data, JsonOptions), "application/json", "tauchplaetze-meine-daten.json");
        }).RequireAuthorization();

        endpoints.MapPost("/{lang}/account/sign-in/passkey-options", async (HttpContext context, IAntiforgery antiforgery, IQueryHandler<GetPasskeySignInOptionsQuery, PasskeyChallenge> options) =>
            await antiforgery.IsRequestValidAsync(context)
                ? Challenge(context, await options.Handle(new GetPasskeySignInOptionsQuery(context.Request.Host.Value!), context.RequestAborted))
                : Results.BadRequest());

        endpoints.MapPost("/{lang}/account/passkeys/options", async (HttpContext context, IAntiforgery antiforgery, IQueryHandler<GetPasskeyCreationOptionsQuery, PasskeyChallenge?> options) =>
            await antiforgery.IsRequestValidAsync(context)
                ? Challenge(context, await options.Handle(new GetPasskeyCreationOptionsQuery(AccountCookie.UserId(context.User)!, context.Request.Host.Value!), context.RequestAborted))
                : Results.BadRequest()).RequireAuthorization();

        return endpoints;
    }

    private static IResult Challenge(HttpContext context, PasskeyChallenge? challenge)
    {
        if (challenge is null)
        {
            return Results.NotFound();
        }

        PasskeyChallengeCookie.Write(context, challenge.State);
        context.Response.Headers.CacheControl = "no-store";
        return Results.Content(challenge.OptionsJson, "application/json");
    }
}
