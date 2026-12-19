using Microsoft.AspNetCore.Identity;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Data.Entities;

namespace Tauchplaetze.Core.Features.Accounts.Queries;

/// <summary>Neue Aufgabe, um einen Passkey für das Konto anzulegen. null für ein unbekanntes oder gesperrtes Konto.</summary>
public record GetPasskeyCreationOptionsQuery(string UserId, string Host);

internal class GetPasskeyCreationOptionsHandler(UserManager<User> users, PasskeyCeremony ceremony) : IQueryHandler<GetPasskeyCreationOptionsQuery, PasskeyChallenge?>
{
    public async Task<PasskeyChallenge?> Handle(GetPasskeyCreationOptionsQuery query, CancellationToken ct = default) =>
        await users.FindByIdAsync(query.UserId) is { BlockedAt: null } user ? await ceremony.ForCreation(user, query.Host) : null;
}
