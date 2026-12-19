using Tauchplaetze.Core.CrossCutting.UseCases;

namespace Tauchplaetze.Core.Features.Accounts.Queries;

/// <summary>Neue Aufgabe für die Anmeldung mit Passkey. Ohne E-Mail: Der Browser bietet die Passkeys an, die er für den Host kennt.</summary>
public record GetPasskeySignInOptionsQuery(string Host);

internal class GetPasskeySignInOptionsHandler(PasskeyCeremony ceremony) : IQueryHandler<GetPasskeySignInOptionsQuery, PasskeyChallenge>
{
    public Task<PasskeyChallenge> Handle(GetPasskeySignInOptionsQuery query, CancellationToken ct = default) => ceremony.ForSignIn(query.Host);
}
