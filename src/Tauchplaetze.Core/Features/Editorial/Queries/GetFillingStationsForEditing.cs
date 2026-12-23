using Microsoft.EntityFrameworkCore;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Data;
using Tauchplaetze.Core.Features.Accounts;
using Tauchplaetze.Core.Features.FillingStations;

namespace Tauchplaetze.Core.Features.Editorial.Queries;

/// <summary>Alle Füllstationen für die Listen der Moderation (Story 016, «Redaktion»). Nur für Moderation und Admin, sonst leer.</summary>
public record GetFillingStationsForEditingQuery(string ModeratorId);

/// <summary>Eine Station in der Liste. <see cref="RemovedAtSusv"/>: Der Eintrag fehlt beim SUSV, die Station bleibt, bis die Moderation entscheidet.</summary>
public record EditableFillingStation(
    Guid Id,
    string Slug,
    string Name,
    string? Locality,
    string? Canton,
    FillingStationStatus Status,
    FillingStationAccess Access,
    bool IsFromSusv,
    bool RemovedAtSusv,
    bool HasApprovedRevision,
    int PendingRevisions,
    DateOnly? CheckedAt,
    DateTimeOffset UpdatedAt)
{
    /// <summary>Ein neuer Eintrag des SUSV, der auf die Bestätigung wartet.</summary>
    public bool IsNewFromSusv => IsFromSusv && Status == FillingStationStatus.Draft;
}

internal class GetFillingStationsForEditingHandler(TauchplaetzeDbContext dbContext, AccountRoles roles) : IQueryHandler<GetFillingStationsForEditingQuery, IReadOnlyList<EditableFillingStation>>
{
    public async Task<IReadOnlyList<EditableFillingStation>> Handle(GetFillingStationsForEditingQuery query, CancellationToken ct = default)
    {
        if (!(await roles.Of(query.ModeratorId)).IsModerator)
        {
            return [];
        }

        return await dbContext.FillingStations.AsNoTracking()
            .OrderBy(s => s.Name)
            .Select(s => new EditableFillingStation(
                s.Id, s.Slug, s.Name, s.Locality, s.Canton, s.Status, s.Access, s.SusvId != null, s.SusvRemovedAt != null,
                dbContext.FillingStationRevisions.Any(r => r.FillingStationId == s.Id && r.Status == RevisionStatus.Approved),
                dbContext.FillingStationRevisions.Count(r => r.FillingStationId == s.Id && r.Status == RevisionStatus.Pending), s.CheckedAt, s.UpdatedAt))
            .ToListAsync(ct);
    }
}
