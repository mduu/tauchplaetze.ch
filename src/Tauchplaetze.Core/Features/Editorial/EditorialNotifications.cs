using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Tauchplaetze.Core.CrossCutting.Hosting;
using Tauchplaetze.Core.CrossCutting.Mail;
using Tauchplaetze.Core.Data.Entities;
using Tauchplaetze.Core.Features.Accounts;

namespace Tauchplaetze.Core.Features.Editorial;

/// <summary>Schaltet die Benachrichtigungen der Redaktion (`Notifications`, `cms.md`, «Benachrichtigungen»).</summary>
public class NotificationOptions
{
    public const string Section = "Notifications";

    /// <summary>Admins erfahren von jeder Änderung der Moderation ohne Freigabe. Gedacht für die Anfangsphase.</summary>
    public bool NotifyAdminsOnModeratorChanges { get; set; } = true;
}

/// <summary>
/// Wer bei welchem Ereignis eine Mail bekommt (`cms.md`, «Benachrichtigungen»). Nie die Person, die gehandelt hat,
/// und nur aktive Konten: bestätigt, nicht gesperrt. Die Mails gehen in die Queue, nach dem Speichern.
/// </summary>
internal class EditorialNotifications(UserManager<User> users, MailDispatcher mail, IOptions<PublicSiteOptions> site, IOptions<NotificationOptions> options)
{
    /// <summary>Ein Vorschlag von Mitwirkenden wartet: an Moderation und Admins.</summary>
    public async Task ProposalSubmitted(Revision revision, string siteName, bool isNewSite, CancellationToken ct)
    {
        var author = await users.FindByIdAsync(revision.AuthorId ?? "");
        var reviewers = (await users.GetUsersInRoleAsync(Roles.Moderator)).Concat(await users.GetUsersInRoleAsync(Roles.Admin)).DistinctBy(u => u.Id);
        foreach (var reviewer in reviewers.Where(r => IsActive(r) && r.Id != revision.AuthorId))
        {
            await mail.Enqueue(reviewer.Email!, reviewer.PreferredCulture,
                new ProposalPendingMail(reviewer.DisplayName, author?.DisplayName ?? "–", siteName, isNewSite, revision.Comment, site.Value.Link("/admin/vorschlaege"), revision is FillingStationRevision), ct);
        }
    }

    /// <summary>Freigegeben: an die Autorin oder den Autor, ausser sie hat selbst freigegeben.</summary>
    public Task Approved(DiveSiteRevision revision, string siteName, string slug, CancellationToken ct) =>
        Approved(revision, siteName, culture => $"/{culture}/site/{slug}", ct);

    public Task StationApproved(FillingStationRevision revision, string stationName, string slug, CancellationToken ct) =>
        Approved(revision, stationName, culture => PublicPaths.FillingStation(culture, slug), ct);

    private async Task Approved(Revision revision, string name, Func<string, string> pathIn, CancellationToken ct)
    {
        if (await AuthorToInform(revision) is { } author)
        {
            await mail.Enqueue(author.Email!, author.PreferredCulture, new ProposalApprovedMail(author.DisplayName, name, site.Value.Link(pathIn(author.PreferredCulture)), revision is FillingStationRevision), ct);
        }
    }

    /// <summary>Abgelehnt: an die Autorin oder den Autor, mit Begründung.</summary>
    public async Task Rejected(Revision revision, string siteName, CancellationToken ct)
    {
        if (await AuthorToInform(revision) is { } author)
        {
            await mail.Enqueue(author.Email!, author.PreferredCulture, new ProposalRejectedMail(author.DisplayName, siteName, revision.ReviewComment, revision is FillingStationRevision), ct);
        }
    }

    /// <summary>Die Moderation hat ohne Freigabe geändert: an die übrigen Admins, solange eingeschaltet.</summary>
    public Task ModeratorChanged(DiveSiteRevision revision, Guid siteId, string siteName, CancellationToken ct) =>
        ModeratorChanged(revision, siteName, $"/admin/plaetze/{siteId}/versionen", ct);

    public Task StationChanged(FillingStationRevision revision, string stationName, CancellationToken ct) =>
        ModeratorChanged(revision, stationName, $"/admin/fuellstationen/{revision.FillingStationId}/versionen", ct);

    private async Task ModeratorChanged(Revision revision, string name, string versionsPath, CancellationToken ct)
    {
        if (!options.Value.NotifyAdminsOnModeratorChanges)
        {
            return;
        }

        var moderator = await users.FindByIdAsync(revision.AuthorId ?? "");
        foreach (var admin in (await users.GetUsersInRoleAsync(Roles.Admin)).Where(a => IsActive(a) && a.Id != revision.AuthorId))
        {
            await mail.Enqueue(admin.Email!, admin.PreferredCulture,
                new ModeratorChangedMail(admin.DisplayName, moderator?.DisplayName ?? "–", name, revision.Number, site.Value.Link(versionsPath)), ct);
        }
    }

    private async Task<User?> AuthorToInform(Revision revision) =>
        revision.AuthorId is { } authorId && authorId != revision.ReviewerId && await users.FindByIdAsync(authorId) is { } author && IsActive(author)
            ? author
            : null;

    private static bool IsActive(User user) => user is { EmailConfirmed: true, BlockedAt: null, Email: not null };
}
