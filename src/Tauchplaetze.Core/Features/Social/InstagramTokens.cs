using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Tauchplaetze.Core.Data;
using Tauchplaetze.Core.Data.Entities;

namespace Tauchplaetze.Core.Features.Social;

/// <summary>
/// Der Token für Instagram. Zuerst gilt der Token aus der Konfiguration. Der Job erneuert ihn nach <see cref="InstagramOptions.RefreshAfter"/>
/// und speichert den neuen Token geschützt in <c>SocialTokens</c>. Scheitert die Erneuerung, gilt der bisherige Token weiter.
/// </summary>
internal class InstagramTokens(
    TauchplaetzeDbContext dbContext,
    InstagramClient client,
    IDataProtectionProvider protection,
    IOptions<InstagramOptions> options,
    TimeProvider time,
    ILogger<InstagramTokens> logger)
{
    private const string Channel = "Instagram";

    private readonly IDataProtector protector = protection.CreateProtector("Social.InstagramToken");

    public async Task<string?> Current(CancellationToken ct)
    {
        var stored = await dbContext.SocialTokens.FirstOrDefaultAsync(t => t.Channel == Channel, ct);
        var token = Unprotect(stored) ?? options.Value.AccessToken;
        if (token is null || stored is not null && time.GetUtcNow() - stored.RefreshedAt < options.Value.RefreshAfter)
        {
            return token;
        }

        try
        {
            var refreshed = await client.Refresh(token, ct);
            stored ??= dbContext.SocialTokens.Add(new SocialToken { Channel = Channel, ProtectedToken = "" }).Entity;
            stored.ProtectedToken = protector.Protect(refreshed);
            stored.RefreshedAt = time.GetUtcNow();
            await dbContext.SaveChangesAsync(ct);
            logger.LogInformation("Instagram token refreshed");
            return refreshed;
        }
        catch (Exception ex) when (ex is InstagramException or HttpRequestException)
        {
            logger.LogWarning(ex, "Instagram token refresh failed, using the current token");
            return token;
        }
    }

    private string? Unprotect(SocialToken? stored)
    {
        if (stored is null)
        {
            return null;
        }

        try
        {
            return protector.Unprotect(stored.ProtectedToken);
        }
        catch (System.Security.Cryptography.CryptographicException ex)
        {
            logger.LogWarning(ex, "Stored Instagram token unreadable, using the configured token");
            return null;
        }
    }
}
