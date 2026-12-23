using Microsoft.Extensions.Localization;
using Tauchplaetze.Core.Features.Editorial;
using Tauchplaetze.Web.Localization;

namespace Tauchplaetze.Web.Features.Editorial;

internal static class RevisionLabels
{
    /// <summary>Der Name, sonst die Herkunft («SUSV», «Erstbestand») oder «gelöschtes Konto».</summary>
    public static string Author(IStringLocalizer<AdminStrings> l, RevisionSummary revision) =>
        revision.AuthorName ?? (revision.Origin == RevisionOrigin.Account ? l["Versions_DeletedAccount"] : l[$"Versions_Origin_{revision.Origin}"]);

    public static string Reviewer(IStringLocalizer<AdminStrings> l, RevisionSummary revision) =>
        revision.ReviewerName ?? l[IsAutomatic(revision) ? "Versions_Automatic" : "Versions_DeletedAccount"];

    /// <summary>Der Erstbestand und Änderungen des SUSV an freigegebenen Stationen gehen ohne Prüfung online. Neue Einträge des SUSV ohne Basis gibt eine Person frei.</summary>
    private static bool IsAutomatic(RevisionSummary revision) =>
        revision.Origin == RevisionOrigin.InitialStock || revision is { Origin: RevisionOrigin.Susv, BaseNumber: not null };
}
