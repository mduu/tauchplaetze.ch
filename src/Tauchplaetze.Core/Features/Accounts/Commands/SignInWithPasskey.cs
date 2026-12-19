using Microsoft.AspNetCore.Identity;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Data.Entities;

namespace Tauchplaetze.Core.Features.Accounts.Commands;

/// <summary>Prüft die Antwort des Browsers auf die Aufgabe aus <see cref="Queries.GetPasskeySignInOptionsQuery"/>. Der Lockout nach falschen Passwörtern gilt hier nicht: Einen Passkey kann niemand raten.</summary>
public record SignInWithPasskeyCommand(string Host, string CredentialJson, string State);

internal class SignInWithPasskeyHandler(UserManager<User> users, PasskeyCeremony ceremony, AccountSignIn signIn) : ICommandHandler<SignInWithPasskeyCommand, SignInOutcome>
{
    public async Task<SignInOutcome> Handle(SignInWithPasskeyCommand command, CancellationToken ct = default)
    {
        if (await ceremony.SignedIn(command.Host, command.CredentialJson, command.State) is not { } proof)
        {
            return new SignInOutcome(SignInStatus.PasskeyFailed);
        }

        var outcome = await signIn.Complete(proof.User, withPasskey: true);
        if (outcome.Status == SignInStatus.Succeeded)
        {
            await users.AddOrUpdatePasskeyAsync(proof.User, proof.Passkey);
        }

        return outcome;
    }
}
