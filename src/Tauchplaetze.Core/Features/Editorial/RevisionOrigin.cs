namespace Tauchplaetze.Core.Features.Editorial;

/// <summary>Woher eine Version stammt. Ohne Person zeigen die Versionen die Herkunft statt «gelöschtes Konto».</summary>
public enum RevisionOrigin
{
    Account,

    /// <summary>Beim Einführen der Versionen aus dem damaligen Stand angelegt.</summary>
    InitialStock,

    Susv,
}
