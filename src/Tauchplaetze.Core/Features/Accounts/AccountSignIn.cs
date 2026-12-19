using Microsoft.AspNetCore.Identity;
using Tauchplaetze.Core.Data.Entities;
using Tauchplaetze.Core.Features.Accounts.Commands;

namespace Tauchplaetze.Core.Features.Accounts;

/// <summary>Letzter Schritt jeder Anmeldung, nachdem Passwort oder Passkey stimmt: Sperre und Bestätigung prüfen, Zeitpunkt merken.</summary>
internal class AccountSignIn(UserManager<User> users, AccountRoles roles, TimeProvider time)
{
    public async Task<SignInOutcome> Complete(User user, bool withPasskey)
    {
        if (user.BlockedAt is not null)
        {
            return new SignInOutcome(SignInStatus.Blocked);
        }

        if (!user.EmailConfirmed)
        {
            return new SignInOutcome(SignInStatus.NotConfirmed);
        }

        if (!withPasskey && await roles.RequiresPasskey(user))
        {
            return new SignInOutcome(SignInStatus.PasskeyRequired);
        }

        user.LastSignInAt = time.GetUtcNow();
        await users.UpdateAsync(user);
        var account = new SignedInAccount(user.Id, user.DisplayName, user.PreferredCulture, [.. await users.GetRolesAsync(user)], withPasskey);
        return new SignInOutcome(SignInStatus.Succeeded, account, !withPasskey && await roles.ShouldUsePasskey(user));
    }
}
