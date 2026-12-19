using System.Globalization;
using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Tauchplaetze.Core.Data.Entities;

namespace Tauchplaetze.Core.Features.Accounts;

/// <summary>Aufgabe für den Browser (WebAuthn) und der geschützte Zustand dazu. Die Web-App gibt den Zustand mit der Antwort des Browsers zurück.</summary>
public record PasskeyChallenge(string OptionsJson, string State);

/// <summary>
/// Stellt die Aufgaben für Passkeys und prüft die Antworten (`cms.md`, «Passkeys»). Eine Aufgabe gilt <see cref="Lifetime"/>.
/// Der Host ist der aus der Adresse der Seite: Ein Passkey gilt nur für ihn.
/// </summary>
internal class PasskeyCeremony(IPasskeyHandler<User> handler, IDataProtectionProvider protection, TimeProvider time)
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(5);

    private const string SignInPurpose = "Tauchplaetze.Passkey.SignIn";

    private const string CreationPurpose = "Tauchplaetze.Passkey.Creation";

    public async Task<PasskeyChallenge> ForSignIn(string host)
    {
        var options = await handler.MakeRequestOptionsAsync(null, Context(host));
        return new PasskeyChallenge(options.RequestOptionsJson, Protect(SignInPurpose, options.AssertionState));
    }

    public async Task<PasskeyChallenge> ForCreation(User user, string host)
    {
        var entity = new PasskeyUserEntity { Id = user.Id, Name = user.Email ?? user.DisplayName, DisplayName = user.DisplayName };
        var options = await handler.MakeCreationOptionsAsync(entity, Context(host));
        return new PasskeyChallenge(options.CreationOptionsJson, Protect(CreationPurpose, options.AttestationState));
    }

    /// <summary>Konto und Passkey mit neuem Zähler. null: Die Antwort ist ungültig, abgelaufen oder gehört zu keinem Konto.</summary>
    public async Task<(User User, UserPasskeyInfo Passkey)?> SignedIn(string host, string credentialJson, string state)
    {
        if (Unprotect(SignInPurpose, state) is not { } assertionState)
        {
            return null;
        }

        var result = await handler.PerformAssertionAsync(new PasskeyAssertionContext { HttpContext = Context(host), CredentialJson = credentialJson, AssertionState = assertionState });
        return result.Succeeded ? (result.User, result.Passkey) : null;
    }

    /// <summary>Der neue Passkey. null: Die Antwort ist ungültig, abgelaufen oder für ein anderes Konto.</summary>
    public async Task<UserPasskeyInfo?> Created(User user, string host, string credentialJson, string state)
    {
        if (Unprotect(CreationPurpose, state) is not { } attestationState)
        {
            return null;
        }

        var result = await handler.PerformAttestationAsync(new PasskeyAttestationContext { HttpContext = Context(host), CredentialJson = credentialJson, AttestationState = attestationState });
        return result.Succeeded && result.UserEntity.Id == user.Id ? result.Passkey : null;
    }

    /// <summary>Nur HTTPS, nur der eigene Host, nie aus einem fremden Frame.</summary>
    public static ValueTask<bool> IsOwnOrigin(PasskeyOriginValidationContext context) => ValueTask.FromResult(
        !context.CrossOrigin
        && Uri.TryCreate(context.Origin, UriKind.Absolute, out var origin)
        && origin.Scheme == Uri.UriSchemeHttps
        && string.Equals(origin.Authority, context.HttpContext.Request.Host.Value, StringComparison.OrdinalIgnoreCase));

    private static DefaultHttpContext Context(string host)
    {
        var context = new DefaultHttpContext();
        context.Request.Scheme = Uri.UriSchemeHttps;
        context.Request.Host = new HostString(host);
        return context;
    }

    private string Protect(string purpose, string? state) =>
        protection.CreateProtector(purpose).Protect($"{time.GetUtcNow().UtcTicks.ToString(CultureInfo.InvariantCulture)}|{state}");

    private string? Unprotect(string purpose, string state)
    {
        try
        {
            var parts = protection.CreateProtector(purpose).Unprotect(state).Split('|', 2);
            var issued = new DateTimeOffset(long.Parse(parts[0], CultureInfo.InvariantCulture), TimeSpan.Zero);
            return time.GetUtcNow() - issued <= Lifetime ? parts[1] : null;
        }
        catch (CryptographicException)
        {
            return null;
        }
    }
}
