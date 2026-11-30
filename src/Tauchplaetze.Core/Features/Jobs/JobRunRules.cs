namespace Tauchplaetze.Core.Features.Jobs;

/// <summary>Regeln für die gespeicherten Läufe (`cms.md`, «Jobs»).</summary>
public static class JobRunRules
{
    /// <summary>Ältere Läufe löscht der nächste Lauf desselben Jobs.</summary>
    public static readonly TimeSpan Retention = TimeSpan.FromDays(30);

    /// <summary>Länge des gespeicherten Fehlertexts.</summary>
    public const int ErrorLength = 1000;
}
