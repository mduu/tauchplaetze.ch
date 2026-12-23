using Microsoft.Extensions.Localization;
using Tauchplaetze.Core.Features.Editorial;
using Tauchplaetze.Web.Localization;

namespace Tauchplaetze.Web.Features.Editorial;

internal static class RevisionLabels
{
    /// <summary>Der Name, sonst die Herkunft («SUSV», «Erstbestand») oder «gelöschtes Konto».</summary>
    public static string Author(IStringLocalizer<AdminStrings> l, RevisionSummary revision) =>
        revision.AuthorName ?? (revision.Origin == RevisionOrigin.Account ? l["Versions_DeletedAccount"] : l[$"Versions_Origin_{revision.Origin}"]);

    /// <summary>Eine Version ohne Person ist ohne Prüfung freigegeben, ausser die Moderation hat entschieden.</summary>
    public static string Reviewer(IStringLocalizer<AdminStrings> l, RevisionSummary revision) =>
        revision.ReviewerName ?? (revision.Origin == RevisionOrigin.Account ? l["Versions_DeletedAccount"] : l["Versions_Automatic"]);
}
