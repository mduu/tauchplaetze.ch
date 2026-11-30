using Microsoft.EntityFrameworkCore;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Data;
using Tauchplaetze.Core.Features.Accounts;

namespace Tauchplaetze.Core.Features.Terrain.Commands;

/// <summary>
/// «Neu rechnen» im Admin-Bereich: Der Job rechnet das Raster des Platzes beim nächsten Lauf neu, auch nach einem Fehler.
/// Das bisherige Raster bleibt bis dahin sichtbar. Nur Moderation und Admin.
/// </summary>
public record RecalculateTerrainCommand(string UserId, Guid DiveSiteId);

internal class RecalculateTerrainHandler(TauchplaetzeDbContext dbContext, AccountRoles roles) : ICommandHandler<RecalculateTerrainCommand, bool>
{
    public async Task<bool> Handle(RecalculateTerrainCommand command, CancellationToken ct = default)
    {
        if (!(await roles.Of(command.UserId)).CanModerate)
        {
            return false;
        }

        var terrain = await dbContext.SiteTerrains.SingleOrDefaultAsync(t => t.DiveSiteId == command.DiveSiteId, ct);
        if (terrain is not null)
        {
            terrain.Status = TerrainStatus.Failed;
            terrain.CheckedAt = DateTimeOffset.MinValue;
            await dbContext.SaveChangesAsync(ct);
        }

        return true;
    }
}
