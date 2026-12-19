using System.Buffers.Text;
using Microsoft.AspNetCore.Identity;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Data.Entities;

namespace Tauchplaetze.Core.Features.Accounts.Commands;

/// <summary>
/// Entfernt einen eigenen Passkey. Admin und Moderation behalten den letzten, sonst würde wieder das Passwort allein genügen.
/// Verlangt das Konto einen Passkey, muss auch die Sitzung einen haben (<paramref name="WithPasskey"/>).
/// </summary>
public record RemovePasskeyCommand(string UserId, bool WithPasskey, string PasskeyId);

internal class RemovePasskeyHandler(UserManager<User> users, AccountRoles roles) : ICommandHandler<RemovePasskeyCommand, AccountResult>
{
    public async Task<AccountResult> Handle(RemovePasskeyCommand command, CancellationToken ct = default)
    {
        if (await users.FindByIdAsync(command.UserId) is not { } user)
        {
            return AccountResult.Fail(AccountError.NotAllowed);
        }

        if (!command.WithPasskey && await roles.RequiresPasskey(user))
        {
            return AccountResult.Fail(AccountError.NotAllowed);
        }

        var passkeys = await users.GetPasskeysAsync(user);
        if (passkeys.FirstOrDefault(p => Base64Url.EncodeToString(p.CredentialId) == command.PasskeyId) is not { } passkey)
        {
            return AccountResult.Ok;
        }

        if (passkeys.Count == 1 && await roles.ShouldUsePasskey(user))
        {
            return AccountResult.Fail(AccountError.LastPasskey);
        }

        return AccountErrors.From(await users.RemovePasskeyAsync(user, passkey.CredentialId));
    }
}
