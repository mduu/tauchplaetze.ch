using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Features.Accounts;
using Tauchplaetze.Core.Features.Accounts.Queries;

namespace Tauchplaetze.Web.Features.Accounts;

/// <summary>
/// Beendet die Anmeldung einer offenen Blazor-Verbindung wie das Cookie. Über die Verbindung kommt kein Request, der das Cookie prüft.
/// Scheitert die Prüfung selbst, bleibt die Verbindung bis zum dritten Fehler in Folge: Wer gerade bearbeitet, verliert sonst seinen Text.
/// </summary>
internal class CircuitAuthentication(ILoggerFactory loggers, IServiceScopeFactory scopes) : RevalidatingServerAuthenticationStateProvider(loggers)
{
    private const int MaxFailures = 3;

    private readonly ILogger logger = loggers.CreateLogger<CircuitAuthentication>();

    private int failures;

    protected override TimeSpan RevalidationInterval => AccountCookie.RevalidateAfter;

    protected override async Task<bool> ValidateAuthenticationStateAsync(AuthenticationState authenticationState, CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var signedIn = scope.ServiceProvider.GetRequiredService<IQueryHandler<GetSignedInAccountQuery, SignedInAccount?>>();
            var account = await AccountCookie.CurrentAccount(authenticationState.User, signedIn, cancellationToken);
            failures = 0;
            return account is not null;
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            failures++;
            logger.LogWarning(exception, "Circuit revalidation failed, attempt {Attempt} of {MaxFailures}", failures, MaxFailures);
            return failures < MaxFailures;
        }
    }
}
