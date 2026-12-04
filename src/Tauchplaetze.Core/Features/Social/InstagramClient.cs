using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;

namespace Tauchplaetze.Core.Features.Social;

/// <summary>
/// Instagram API mit Instagram Login (Content Publishing). Ein Post entsteht in drei Schritten:
/// Container mit der Bild-URL anlegen, warten bis Instagram das Bild geladen hat, veröffentlichen.
/// </summary>
internal class InstagramClient(HttpClient http, IOptions<InstagramOptions> options, TimeProvider time)
{
    private const int StatusChecks = 10;

    private static readonly TimeSpan StatusInterval = TimeSpan.FromSeconds(3);

    /// <summary>Ein Fehler bei Instagram oder beim Speichern des Bilds, nach dem der Job weiterläuft: Ablehnung, Netz, Timeout, unerwartete Antwort.</summary>
    public static bool IsFailure(Exception ex, CancellationToken ct) =>
        ex is InstagramException or HttpRequestException or JsonException or Azure.RequestFailedException || ex is TaskCanceledException && !ct.IsCancellationRequested;

    /// <summary>
    /// Legt den Container an und wartet, bis Instagram das Bild geladen hat. Noch kein Post: Scheitert dieser Schritt, darf ein späterer Lauf es erneut versuchen.
    /// </summary>
    public async Task<PreparedPost> Prepare(string token, Uri imageUrl, SocialPostKind kind, string? caption, CancellationToken ct)
    {
        var userId = await UserId(token, ct);
        var fields = new Dictionary<string, string> { ["image_url"] = imageUrl.ToString() };
        if (kind == SocialPostKind.Story)
        {
            fields["media_type"] = "STORIES";
        }
        else if (caption is not null)
        {
            fields["caption"] = caption;
        }

        var container = await Post<IdResponse>(token, $"{userId}/media", fields, ct);
        await WaitUntilFinished(token, container.Id, ct);
        return new PreparedPost(userId, container.Id);
    }

    /// <summary>Veröffentlicht den Container und gibt die ID des Posts zurück. Nach einem Fehler ist offen, ob der Post erschien.</summary>
    public async Task<string> Publish(string token, PreparedPost prepared, CancellationToken ct)
    {
        var post = await Post<IdResponse>(token, $"{prepared.UserId}/media_publish", new() { ["creation_id"] = prepared.ContainerId }, ct);
        return post.Id;
    }

    /// <summary>Erneuert einen lange gültigen Token um 60 Tage. Er muss mindestens 24 Stunden alt sein.</summary>
    public async Task<string> Refresh(string token, CancellationToken ct)
    {
        var url = $"{options.Value.RefreshEndpoint}?grant_type=ig_refresh_token&access_token={Uri.EscapeDataString(token)}";
        using var response = await http.GetAsync(url, ct);
        await EnsureSuccess(response, ct);
        var refreshed = await response.Content.ReadFromJsonAsync<TokenResponse>(ct);
        return refreshed?.AccessToken ?? throw new InstagramException("Refresh without token");
    }

    private async Task<string> UserId(string token, CancellationToken ct)
    {
        var me = await Get<UserResponse>(token, "me?fields=user_id", ct);
        return me.UserId ?? throw new InstagramException("No user_id");
    }

    private async Task WaitUntilFinished(string token, string containerId, CancellationToken ct)
    {
        for (var i = 0; i < StatusChecks; i++)
        {
            var status = await Get<StatusResponse>(token, $"{containerId}?fields=status_code", ct);
            switch (status.StatusCode)
            {
                case "FINISHED":
                    return;
                case "ERROR" or "EXPIRED":
                    throw new InstagramException($"Container {status.StatusCode}");
            }

            await Task.Delay(StatusInterval, time, ct);
        }

        throw new InstagramException("Container not finished in time");
    }

    private async Task<T> Get<T>(string token, string path, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"{options.Value.ApiBase}/{path}");
        return await Send<T>(request, token, ct);
    }

    private async Task<T> Post<T>(string token, string path, Dictionary<string, string> fields, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, $"{options.Value.ApiBase}/{path}") { Content = new FormUrlEncodedContent(fields) };
        return await Send<T>(request, token, ct);
    }

    private async Task<T> Send<T>(HttpRequestMessage request, string token, CancellationToken ct)
    {
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var response = await http.SendAsync(request, ct);
        await EnsureSuccess(response, ct);
        return await response.Content.ReadFromJsonAsync<T>(ct) ?? throw new InstagramException("Empty response");
    }

    private static async Task EnsureSuccess(HttpResponseMessage response, CancellationToken ct)
    {
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(ct);
            throw new InstagramException($"HTTP {(int)response.StatusCode}: {body[..Math.Min(body.Length, 300)]}");
        }
    }

    private record IdResponse([property: JsonPropertyName("id")] string Id);

    private record UserResponse([property: JsonPropertyName("user_id")] string? UserId);

    private record StatusResponse([property: JsonPropertyName("status_code")] string? StatusCode);

    private record TokenResponse([property: JsonPropertyName("access_token")] string? AccessToken);
}

/// <summary>Ein Container, den Instagram geladen hat und der bereit zum Veröffentlichen ist.</summary>
internal record PreparedPost(string UserId, string ContainerId);

/// <summary>Instagram hat eine Anfrage abgelehnt oder nicht beantwortet.</summary>
internal class InstagramException(string message) : Exception(message);
