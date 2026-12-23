using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Tauchplaetze.Core.CrossCutting.UseCases;
using Tauchplaetze.Core.Data;
using Tauchplaetze.Core.Data.Entities;
using Tauchplaetze.Core.Features.Editorial;
using Tauchplaetze.Core.Features.Media;

namespace Tauchplaetze.Core.Features.Accounts.Queries;

/// <summary>Alle gespeicherten Daten eines Kontos (nDSG Art. 25 und 28, `cms.md`, «Auskunft und Herausgabe»). <c>null</c> für ein unbekanntes Konto.</summary>
public record GetPersonalDataQuery(string UserId);

/// <summary>Die Daten eines Kontos mit seinen Beiträgen und Freigaben.</summary>
public record PersonalData(
    string Email,
    string DisplayName,
    bool ShowNamePublicly,
    string PreferredCulture,
    IReadOnlyList<string> Roles,
    bool EmailConfirmed,
    DateTimeOffset? BlockedAt,
    IReadOnlyList<RevisionReference> Contributions,
    IReadOnlyList<RevisionReference> Reviews,
    IReadOnlyList<PhotoReference>? Photos = null,
    DateTimeOffset? CreatedAt = null,
    DateTimeOffset? LastSignInAt = null,
    IReadOnlyList<ReportReference>? Reports = null,
    IReadOnlyList<PasskeyReference>? Passkeys = null)
{
    [JsonIgnore]
    public IReadOnlyList<PhotoReference> PhotoList => Photos ?? [];

    [JsonIgnore]
    public IReadOnlyList<ReportReference> ReportList => Reports ?? [];

    [JsonIgnore]
    public IReadOnlyList<PasskeyReference> PasskeyList => Passkeys ?? [];
}

/// <summary>Ein Passkey: Name, den die Person gewählt hat, und Datum.</summary>
public record PasskeyReference(string Name, DateTimeOffset CreatedAt);

/// <summary>Eine eigene Meldung mit Platz, Datum, Werten und Kommentar.</summary>
public record ReportReference(string SiteSlug, string SiteName, DateOnly Date, decimal Visibility, decimal? Temperature, int? TemperatureDepth, string? Comment, bool IsHidden);

/// <summary>Ein hochgeladenes Foto mit Platz oder Station, Fotograf, Datum, Legenden und ob es öffentlich ist.</summary>
public record PhotoReference(Guid Id, string SiteSlug, string SiteName, string Photographer, string? PhotographerUrl, int? Depth, DateTimeOffset UploadedAt, bool IsPublic, IReadOnlyList<MediaText> Texts, RevisionSubject Subject = RevisionSubject.DiveSite);

internal class GetPersonalDataHandler(TauchplaetzeDbContext dbContext, UserManager<User> users, AccountRevisions revisions) : IQueryHandler<GetPersonalDataQuery, PersonalData?>
{
    public async Task<PersonalData?> Handle(GetPersonalDataQuery query, CancellationToken ct = default)
    {
        var user = await users.FindByIdAsync(query.UserId);
        if (user is null)
        {
            return null;
        }

        var contributions = await revisions.Contributions(user.Id, ct);
        var reviews = await revisions.Reviews(user.Id, ct);

        return new PersonalData(
            user.Email ?? "",
            user.DisplayName,
            user.ShowNamePublicly,
            user.PreferredCulture,
            [.. await users.GetRolesAsync(user)],
            user.EmailConfirmed,
            user.BlockedAt,
            contributions,
            reviews,
            await PhotosOf(user.Id, ct),
            user.CreatedAt,
            user.LastSignInAt,
            await ReportsOf(user.Id, ct),
            [.. (await users.GetPasskeysAsync(user)).OrderBy(p => p.CreatedAt).Select(p => new PasskeyReference(p.Name ?? "", p.CreatedAt))]);
    }

    private async Task<IReadOnlyList<PhotoReference>> PhotosOf(string userId, CancellationToken ct)
    {
        var photos = await dbContext.MediaItems.AsNoTracking().Include(m => m.Translations).Where(m => m.UploadedBy == userId).OrderByDescending(m => m.UploadedAt).ToListAsync(ct);
        var siteIds = photos.Select(p => p.DiveSiteId).OfType<Guid>().ToHashSet();
        var stationIds = photos.Select(p => p.FillingStationId).OfType<Guid>().ToHashSet();
        var sites = await dbContext.DiveSites.Where(d => siteIds.Contains(d.Id)).ToDictionaryAsync(d => d.Id, d => (d.Slug, d.Name), ct);
        var stations = await dbContext.FillingStations.Where(s => stationIds.Contains(s.Id)).ToDictionaryAsync(s => s.Id, s => (s.Slug, s.Name), ct);

        return [.. photos.Where(p => p.DiveSiteId is not null || p.FillingStationId is not null).Select(p =>
        {
            var (slug, name) = p.FillingStationId is { } stationId ? stations[stationId] : sites[p.DiveSiteId!.Value];
            return new PhotoReference(
                p.Id, slug, name, p.Photographer, p.PhotographerUrl, p.Depth, p.UploadedAt, p.IsPublic,
                [.. p.Translations.OrderBy(t => t.Culture, StringComparer.Ordinal).Select(t => new MediaText(t.Culture.Trim(), t.Caption, t.AltText))],
                p.FillingStationId is null ? RevisionSubject.DiveSite : RevisionSubject.FillingStation);
        })];
    }

    private async Task<IReadOnlyList<ReportReference>> ReportsOf(string userId, CancellationToken ct) =>
        await dbContext.Reports
            .AsNoTracking()
            .Where(r => r.AuthorId == userId)
            .Join(dbContext.DiveSites, r => r.DiveSiteId, d => d.Id, (r, d) => new { d.Slug, d.Name, Report = r })
            .OrderByDescending(r => r.Report.Date)
            .Select(r => new ReportReference(r.Slug, r.Name, r.Report.Date, r.Report.Visibility, r.Report.Temperature, r.Report.TemperatureDepth, r.Report.Comment, r.Report.HiddenAt != null))
            .ToListAsync(ct);
}
