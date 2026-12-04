namespace Tauchplaetze.Core.Features.Social;

/// <summary>Automatische Posts auf Instagram (Story 009, `infrastructure.md`). Lokal aus.</summary>
public class InstagramOptions
{
    public const string Section = "Instagram";

    public bool Enabled { get; set; }

    /// <summary>Lange gültiger Token aus dem Key Vault (<c>Instagram--AccessToken</c>). Nach der ersten Erneuerung gilt der Token in der Datenbank.</summary>
    public string? AccessToken { get; set; }

    public string ApiBase { get; set; } = "https://graph.instagram.com/v23.0";

    public string RefreshEndpoint { get; set; } = "https://graph.instagram.com/refresh_access_token";

    /// <summary>So alt darf der Token werden, bevor der Job ihn erneuert. Instagram-Tokens gelten 60 Tage.</summary>
    public TimeSpan RefreshAfter { get; set; } = TimeSpan.FromDays(7);

    public bool IsActive => Enabled && !string.IsNullOrEmpty(AccessToken);
}
