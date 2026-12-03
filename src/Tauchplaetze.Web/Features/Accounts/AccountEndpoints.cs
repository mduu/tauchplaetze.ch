using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication.Cookies;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Features.Accounts.Commands;
using Tauchplaetze.Core.Features.Accounts.Queries;
using Tauchplaetze.Web.CrossCutting.Localization;

namespace Tauchplaetze.Web.Features.Accounts;

internal static class AccountEndpoints
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    /// <remarks>
    /// Der Sprachwechsel ist ein GET mit Seiteneffekt: Er ist ein Link im Kopf jeder Seite. Er ändert nur die Sprache der eigenen Person,
    /// und das Cookie geht wegen SameSite=Lax bei fremden Seiten nur mit einem Klick mit.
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

        return endpoints;
    }
}
