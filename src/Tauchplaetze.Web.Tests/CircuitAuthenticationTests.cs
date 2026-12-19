using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Features.Accounts;
using Tauchplaetze.Core.Features.Accounts.Queries;
using Tauchplaetze.Web.Features.Accounts;

namespace Tauchplaetze.Web.Tests;

public class CircuitAuthenticationTests
{
    private static readonly SignedInAccount Account = new("mod-1", "Anna", "de", [Roles.Moderator]);

    [Fact]
    public async Task Eine_offene_Verbindung_endet_sobald_das_Konto_einen_Passkey_verlangt()
    {
        // Arrange
        var passkeyRequired = false;
        var signedIn = new FakeQuery<GetSignedInAccountQuery, SignedInAccount?>(query => passkeyRequired && !query.WithPasskey ? null : Account);
        using var circuit = Circuit(signedIn);
        var ended = End(circuit);

        // Act
        passkeyRequired = true;
        var state = await ended;

        // Assert
        Assert.False(state.User.Identity?.IsAuthenticated ?? false);
    }

    [Fact]
    public async Task Ein_Fehler_der_Datenbank_beendet_die_Verbindung_erst_beim_dritten_Mal_in_Folge()
    {
        // Arrange
        var signedIn = new FakeQuery<GetSignedInAccountQuery, SignedInAccount?>(_ => throw new TimeoutException());
        using var circuit = Circuit(signedIn);

        // Act
        await End(circuit);

        // Assert
        Assert.Equal(3, signedIn.Calls);
    }

    private static FastCircuitAuthentication Circuit(FakeQuery<GetSignedInAccountQuery, SignedInAccount?> signedIn)
    {
        var services = new ServiceCollection()
            .AddSingleton<IQueryHandler<GetSignedInAccountQuery, SignedInAccount?>>(signedIn)
            .BuildServiceProvider();
        return new FastCircuitAuthentication(services.GetRequiredService<IServiceScopeFactory>());
    }

    private static Task<AuthenticationState> End(FastCircuitAuthentication circuit)
    {
        var ended = new TaskCompletionSource<AuthenticationState>();
        circuit.SetAuthenticationState(Task.FromResult(new AuthenticationState(
            new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, Account.UserId)], "test")))));
        circuit.AuthenticationStateChanged += async state => ended.TrySetResult(await state);
        return ended.Task.WaitAsync(TimeSpan.FromSeconds(10), TestContext.Current.CancellationToken);
    }

    private sealed class FastCircuitAuthentication(IServiceScopeFactory scopes) : CircuitAuthentication(NullLoggerFactory.Instance, scopes)
    {
        protected override TimeSpan RevalidationInterval => TimeSpan.FromMilliseconds(20);
    }
}
