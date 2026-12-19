using System.Buffers.Text;
using Microsoft.AspNetCore.Identity;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Data.Entities;

namespace Tauchplaetze.Core.Features.Accounts.Queries;

/// <summary>Die eigenen Passkeys, der älteste zuerst.</summary>
public record GetPasskeysQuery(string UserId);

/// <summary>Passkeys eines Kontos. <see cref="Expected"/>: Das Konto ist Admin oder Moderation und soll einen haben.</summary>
public record AccountPasskeys(IReadOnlyList<PasskeySummary> Items, bool Expected);

/// <summary>Ein Passkey mit Name und Datum, ohne Schlüssel.</summary>
public record PasskeySummary(string Id, string Name, DateTimeOffset CreatedAt);

internal class GetPasskeysHandler(UserManager<User> users, AccountRoles roles) : IQueryHandler<GetPasskeysQuery, AccountPasskeys>
{
    public async Task<AccountPasskeys> Handle(GetPasskeysQuery query, CancellationToken ct = default)
    {
        if (await users.FindByIdAsync(query.UserId) is not { } user)
        {
            return new AccountPasskeys([], false);
        }

        var passkeys = await users.GetPasskeysAsync(user);
        return new AccountPasskeys(
            [.. passkeys.OrderBy(p => p.CreatedAt).Select(p => new PasskeySummary(Base64Url.EncodeToString(p.CredentialId), p.Name ?? "", p.CreatedAt))],
            await roles.ShouldUsePasskey(user));
    }
}
