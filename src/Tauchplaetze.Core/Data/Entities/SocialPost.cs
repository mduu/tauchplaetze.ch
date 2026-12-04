using Tauchplaetze.Core.Features.Social;

namespace Tauchplaetze.Core.Data.Entities;

/// <summary>Ein veröffentlichter Post auf Instagram (`datastructure.md`, «SocialPost»).</summary>
internal class SocialPost
{
    public long Id { get; set; }

    public DateOnly Date { get; set; }

    public SocialPostKind Kind { get; set; }

    public required string DiveSiteSlugs { get; set; }

    /// <summary>Das gezeigte Titelbild. So lässt sich nachweisen, welches Foto mit welcher Erlaubnis erschien.</summary>
    public Guid? MediaId { get; set; }

    public required string ExternalId { get; set; }

    public DateTimeOffset PostedAt { get; set; }
}

/// <summary>Der aktuelle Token eines Kanals, geschützt mit Data Protection. Er ersetzt den Token aus der Konfiguration nach der ersten Erneuerung.</summary>
internal class SocialToken
{
    public required string Channel { get; set; }

    public required string ProtectedToken { get; set; }

    public DateTimeOffset RefreshedAt { get; set; }
}
