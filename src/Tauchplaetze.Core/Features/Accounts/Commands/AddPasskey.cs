using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Tauchplaetze.Core.CrossCutting.Mail;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Data.Entities;

namespace Tauchplaetze.Core.Features.Accounts.Commands;

/// <summary>
/// Speichert einen neuen Passkey aus der Antwort des Browsers auf die Aufgabe aus <see cref="Queries.GetPasskeyCreationOptionsQuery"/>.
/// Verlangt das Konto einen Passkey, muss auch die Sitzung einen haben (<paramref name="WithPasskey"/>).
/// Das Konto bekommt eine Mail mit Link auf <paramref name="PasskeysPath"/>.
/// </summary>
public record AddPasskeyCommand(string UserId, bool WithPasskey, string Host, string CredentialJson, string State, string Name, string PasskeysPath);

internal class AddPasskeyHandler(UserManager<User> users, AccountRoles roles, PasskeyCeremony ceremony, MailDispatcher mail, IOptions<PublicSiteOptions> site)
    : ICommandHandler<AddPasskeyCommand, AccountResult>
{
    public const int MaxPasskeys = 10;

    private const int MaxNameLength = 60;

    public async Task<AccountResult> Handle(AddPasskeyCommand command, CancellationToken ct = default)
    {
        if (await users.FindByIdAsync(command.UserId) is not { } user)
        {
            return AccountResult.Fail(AccountError.NotAllowed);
        }

        if (user.BlockedAt is not null)
        {
            return AccountResult.Fail(AccountError.Blocked);
        }

        if (!command.WithPasskey && await roles.RequiresPasskey(user))
        {
            return AccountResult.Fail(AccountError.NotAllowed);
        }

        var name = command.Name.Trim();
        if (name.Length is 0 or > MaxNameLength)
        {
            return AccountResult.Fail(AccountError.InvalidPasskeyName);
        }

        if ((await users.GetPasskeysAsync(user)).Count >= MaxPasskeys)
        {
            return AccountResult.Fail(AccountError.TooManyPasskeys);
        }

        if (await ceremony.Created(user, command.Host, command.CredentialJson, command.State) is not { } passkey)
        {
            return AccountResult.Fail(AccountError.PasskeyFailed);
        }

        passkey.Name = name;
        var result = AccountErrors.From(await users.AddOrUpdatePasskeyAsync(user, passkey));
        if (result.Succeeded && user.Email is { } email)
        {
            await mail.Enqueue(email, user.PreferredCulture, new PasskeyAddedMail(user.DisplayName, site.Value.Link(command.PasskeysPath)), ct);
        }

        return result;
    }
}
