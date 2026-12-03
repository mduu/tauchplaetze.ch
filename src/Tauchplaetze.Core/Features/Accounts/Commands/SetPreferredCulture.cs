using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Data.Entities;

namespace Tauchplaetze.Core.Features.Accounts.Commands;

/// <summary>Merkt sich die Sprache, die eine angemeldete Person im Kopf der Seite wählt (`i18n.md`, «URLs»). Ohne Konto: nichts.</summary>
public record SetPreferredCultureCommand(string UserId, string Culture);

internal class SetPreferredCultureHandler(UserManager<User> users, ILogger<SetPreferredCultureHandler> logger) : ICommandHandler<SetPreferredCultureCommand, Unit>
{
    public async Task<Unit> Handle(SetPreferredCultureCommand command, CancellationToken ct = default)
    {
        if (await users.FindByIdAsync(command.UserId) is { } user && user.PreferredCulture != command.Culture)
        {
            user.PreferredCulture = command.Culture;
            if (await users.UpdateAsync(user) is { Succeeded: false } result)
            {
                logger.LogWarning("Preferred culture not saved for {UserId}: {Errors}", user.Id, string.Join(", ", result.Errors.Select(e => e.Code)));
            }
        }

        return Unit.Value;
    }
}
