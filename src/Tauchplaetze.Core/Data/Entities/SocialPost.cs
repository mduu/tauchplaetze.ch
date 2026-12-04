using Tauchplaetze.Core.Features.Social;

namespace Tauchplaetze.Core.Data.Entities;

/// <summary>Ein reservierter oder veröffentlichter Post auf Instagram (`datastructure.md`, «SocialPost»).</summary>
internal class SocialPost
{
    public long Id { get; set; }

    public DateOnly Date { get; set; }

    public SocialPostKind Kind { get; set; }

    public required string DiveSiteSlugs { get; set; }

    /// <summary>Das gezeigte Titelbild. So lässt sich nachweisen, welches Foto mit welcher Erlaubnis erschien.</summary>
    public Guid? MediaId { get; set; }

    /// <summary>ID des Posts bei Instagram. <c>null</c>: reserviert, aber nicht sicher erschienen. Der Job versucht ihn nie ein zweites Mal.</summary>
    public string? ExternalId { get; set; }

    /// <summary>Zeitpunkt der Reservierung, kurz vor dem Senden. Der Name bleibt, die Abweichung beträgt Sekunden.</summary>
    public DateTimeOffset PostedAt { get; set; }
}

/// <summary>Der aktuelle Token eines Kanals, geschützt mit Data Protection. Er ersetzt den Token aus der Konfiguration nach der ersten Erneuerung.</summary>
internal class SocialToken
{
    public required string Channel { get; set; }

    public required string ProtectedToken { get; set; }

    public DateTimeOffset RefreshedAt { get; set; }
}
