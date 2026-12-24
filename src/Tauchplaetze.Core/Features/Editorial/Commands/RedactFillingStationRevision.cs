using Microsoft.EntityFrameworkCore;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Data;
using Tauchplaetze.Core.Features.Accounts;

namespace Tauchplaetze.Core.Features.Editorial.Commands;

/// <summary>Schwärzt eine Version einer Füllstation, mit denselben Regeln wie bei den Plätzen (<see cref="RedactRevisionCommand"/>).</summary>
public record RedactFillingStationRevisionCommand(string ModeratorId, Guid FillingStationId, int Number, bool Redact = true);

internal class RedactFillingStationRevisionHandler(TauchplaetzeDbContext dbContext, FillingStationRevisionWriter revisions, AccountRoles roles, TimeProvider time)
    : ICommandHandler<RedactFillingStationRevisionCommand, EditorialResult>
{
    public async Task<EditorialResult> Handle(RedactFillingStationRevisionCommand command, CancellationToken ct = default)
    {
        var rights = await roles.Of(command.ModeratorId);
        if (command.Redact ? !rights.CanModerate : !rights.CanAdminister)
        {
            return EditorialResult.Fail(rights.IsBlocked ? EditorialError.Blocked : EditorialError.NotAllowed);
        }

        var revision = await dbContext.FillingStationRevisions.SingleOrDefaultAsync(r => r.FillingStationId == command.FillingStationId && r.Number == command.Number, ct);
        if (revision is null)
        {
            return EditorialResult.Fail(EditorialError.NotFound);
        }

        var published = await revisions.LatestApproved(command.FillingStationId, ct);
        if (RevisionFlow.Redact(revision, command.Redact, published, command.ModeratorId, time.GetUtcNow()) is { } error)
        {
            return EditorialResult.Fail(error);
        }

        if (!await dbContext.TrySave(ct))
        {
            return EditorialResult.Fail(EditorialError.Conflict);
        }

        return new EditorialResult([], Number: revision.Number, Status: revision.Status, FillingStationId: revision.FillingStationId);
    }
}
