using Microsoft.AspNetCore.Identity;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Data.Entities;

namespace Tauchplaetze.Core.Features.Accounts.Commands;

/// <summary>Prüft E-Mail und Passwort. Zählt Fehlversuche (Lockout) und merkt sich die letzte erfolgreiche Anmeldung. Das Cookie setzt die Web-App.</summary>
public record SignInCommand(string Email, string Password);

/// <summary>Status und, bei Erfolg, das Konto. <see cref="PasskeyMissing"/>: Admin oder Moderation ohne Passkey.</summary>
public record SignInOutcome(SignInStatus Status, SignedInAccount? Account = null, bool PasskeyMissing = false);

internal class SignInHandler(UserManager<User> users, AccountSignIn signIn) : ICommandHandler<SignInCommand, SignInOutcome>
{
    public async Task<SignInOutcome> Handle(SignInCommand command, CancellationToken ct = default)
    {
        var user = await users.FindByEmailAsync(command.Email.Trim());
        if (user is null)
        {
            return new SignInOutcome(SignInStatus.Failed);
        }

        if (await users.IsLockedOutAsync(user))
        {
            return new SignInOutcome(SignInStatus.LockedOut);
        }

        if (!await users.CheckPasswordAsync(user, command.Password))
        {
            await users.AccessFailedAsync(user);
            return new SignInOutcome(await users.IsLockedOutAsync(user) ? SignInStatus.LockedOut : SignInStatus.Failed);
        }

        await users.ResetAccessFailedCountAsync(user);

        return await signIn.Complete(user, withPasskey: false);
    }
}
