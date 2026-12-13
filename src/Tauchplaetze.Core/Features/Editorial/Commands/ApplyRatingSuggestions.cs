using Microsoft.EntityFrameworkCore;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Data;
using Tauchplaetze.Core.Features.Accounts;
using Tauchplaetze.Core.Features.DiveSites;

namespace Tauchplaetze.Core.Features.Editorial.Commands;

/// <summary>
/// Übernimmt die gewählten Vorschläge der Erstbewertung (Story 015) als freigegebene Version pro Platz. Nur Moderation und Admin.
/// Füllt nur leere Bewertungen. Was inzwischen jemand bewertet hat, bleibt.
/// </summary>
public record ApplyRatingSuggestionsCommand(string EditorId, IReadOnlyList<RatingChoice> Choices);

/// <summary>Die gewählten Werte für einen Platz. <c>null</c> heisst «nicht übernehmen».</summary>
public record RatingChoice(Guid DiveSiteId, byte? Difficulty, byte? Wall, byte? Current, byte? Wrecks, bool Cave);

/// <summary>
/// Ergebnis: geänderte Plätze und übersprungene (nicht öffentlich, ungültig oder gleichzeitig geändert). <see cref="Allowed"/> <c>false</c> ohne Recht.
/// </summary>
public record ApplyRatingSuggestionsResult(bool Allowed, int Updated, int Skipped = 0);

internal class ApplyRatingSuggestionsHandler(TauchplaetzeDbContext dbContext, AccountRoles roles, RevisionWriter revisions)
    : ICommandHandler<ApplyRatingSuggestionsCommand, ApplyRatingSuggestionsResult>
{
    public const string Comment = "Erstbewertung: Schätzung aus Seegrund und Gewässer";

    public async Task<ApplyRatingSuggestionsResult> Handle(ApplyRatingSuggestionsCommand command, CancellationToken ct = default)
    {
        if (!(await roles.Of(command.EditorId)).CanModerate)
        {
            return new ApplyRatingSuggestionsResult(false, 0);
        }

        var (updated, skipped) = (0, 0);
        foreach (var choice in command.Choices.DistinctBy(c => c.DiveSiteId))
        {
            switch (await Apply(choice, command.EditorId, ct))
            {
                case Outcome.Updated:
                    updated++;
                    break;
                case Outcome.Skipped:
                    skipped++;
                    break;
            }
        }

        return new ApplyRatingSuggestionsResult(true, updated, skipped);
    }

    /// <summary>Speichert jeden Platz für sich: Ein Konflikt bei einem Platz verwirft nicht den ganzen Lauf.</summary>
    private async Task<Outcome> Apply(RatingChoice choice, string editorId, CancellationToken ct)
    {
        var site = await dbContext.DiveSites
            .Include(d => d.Translations).Include(d => d.EntryPoints).ThenInclude(e => e.Translations).Include(d => d.Notices).ThenInclude(n => n.Translations)
            .SingleOrDefaultAsync(d => d.Id == choice.DiveSiteId && d.Status == DiveSiteStatus.Published, ct);
        var latest = await dbContext.DiveSiteRevisions
            .Where(r => r.DiveSiteId == choice.DiveSiteId && r.Status == RevisionStatus.Approved)
            .OrderByDescending(r => r.Number)
            .FirstOrDefaultAsync(ct);
        if (site is null || latest is null)
        {
            return Outcome.Skipped;
        }

        var current = await revisions.Load(latest, ct);
        var content = Filled(current, choice);
        if (content == current)
        {
            return Outcome.Unchanged;
        }

        if (ContentValidation.Errors(content, waterBodyExists: true).Count > 0)
        {
            return Outcome.Skipped;
        }

        try
        {
            await revisions.Append(site, content, latest.Number, editorId, Comment, approve: true, ct);
            await dbContext.SaveChangesAsync(ct);
            return Outcome.Updated;
        }
        catch (DbUpdateException)
        {
            dbContext.ChangeTracker.Clear();
            return Outcome.Skipped;
        }
    }

    private static DiveSiteContent Filled(DiveSiteContent content, RatingChoice choice) => content with
    {
        DifficultyRating = content.DifficultyRating ?? choice.Difficulty,
        WallRating = content.WallRating ?? choice.Wall,
        CurrentRating = content.CurrentRating ?? choice.Current,
        WrecksRating = content.WrecksRating ?? choice.Wrecks,
        Features = choice.Cave ? content.Features | DiveSiteFeatures.Cave : content.Features,
    };

    private enum Outcome
    {
        Updated,
        Unchanged,
        Skipped,
    }
}
