using Microsoft.EntityFrameworkCore;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Data;
using Tauchplaetze.Core.Features.Accounts;

namespace Tauchplaetze.Core.Features.WaterBodies.Commands;

/// <summary>Speichert Grund und «bekannt für» eines Gewässers (Story 014). Nur Moderation und Admin. Leerer Text heisst «keiner».</summary>
public record UpdateWaterBodyProfileCommand(string EditorId, int WaterBodyId, WaterBodyBottom Bottom, string? KnownForDe, string? KnownForEn, string? KnownForFr, string? KnownForIt);

/// <summary>Ergebnis von <see cref="UpdateWaterBodyProfileCommand"/>.</summary>
public enum UpdateWaterBodyProfileResult
{
    Saved,

    NotAllowed,

    NotFound,

    TooLong,
}

internal class UpdateWaterBodyProfileHandler(TauchplaetzeDbContext dbContext, AccountRoles roles) : ICommandHandler<UpdateWaterBodyProfileCommand, UpdateWaterBodyProfileResult>
{
    private static readonly WaterBodyBottom AllBottoms = Enum.GetValues<WaterBodyBottom>().Aggregate((a, b) => a | b);

    public async Task<UpdateWaterBodyProfileResult> Handle(UpdateWaterBodyProfileCommand command, CancellationToken ct = default)
    {
        if (!(await roles.Of(command.EditorId)).CanModerate)
        {
            return UpdateWaterBodyProfileResult.NotAllowed;
        }

        string?[] texts = [command.KnownForDe, command.KnownForEn, command.KnownForFr, command.KnownForIt];
        if (texts.Any(t => Clean(t)?.Length > WaterBodyProfileRules.KnownForLength))
        {
            return UpdateWaterBodyProfileResult.TooLong;
        }

        var water = await dbContext.WaterBodies.SingleOrDefaultAsync(w => w.Id == command.WaterBodyId, ct);
        if (water is null)
        {
            return UpdateWaterBodyProfileResult.NotFound;
        }

        water.Bottom = command.Bottom & AllBottoms;
        water.KnownForDe = Clean(command.KnownForDe);
        water.KnownForEn = Clean(command.KnownForEn);
        water.KnownForFr = Clean(command.KnownForFr);
        water.KnownForIt = Clean(command.KnownForIt);
        await dbContext.SaveChangesAsync(ct);
        return UpdateWaterBodyProfileResult.Saved;
    }

    private static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}
