namespace Tauchplaetze.Core.Features.Social;

/// <summary>Automatische Posts auf Instagram (Story 009, `infrastructure.md`). Lokal aus.</summary>
public class InstagramOptions
{
    public const string Section = "Instagram";

    public bool Enabled { get; set; }

    /// <summary>Systemnutzer-Token aus dem Key Vault (<c>Instagram--AccessToken</c>). Er läuft nie ab.</summary>
    public string? AccessToken { get; set; }

    /// <summary>ID des Instagram-Kontos in der Graph API.</summary>
    public string? AccountId { get; set; }

    public string ApiBase { get; set; } = "https://graph.facebook.com/v23.0";

    public bool IsActive => Enabled && !string.IsNullOrEmpty(AccessToken) && !string.IsNullOrEmpty(AccountId);
}
