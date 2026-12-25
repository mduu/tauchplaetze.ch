using Tauchplaetze.Core.CrossCutting.UseCases;

namespace Tauchplaetze.Core.Features.FillingStations.Queries;

/// <summary>E-Mail und Telefon einer öffentlichen Station, erst auf Klick (Story 016, «Kontakt»). <c>null</c>: unbekannt oder nicht öffentlich.</summary>
public record GetFillingStationContactQuery(string Slug);

/// <summary><see cref="PhoneLink"/>: Ziel für <c>tel:</c>, nur bei einer wählbaren Nummer.</summary>
public record FillingStationContact(string? Email, string? Phone, string? PhoneLink);

internal class GetFillingStationContactHandler(PublicFillingStations publicStations) : IQueryHandler<GetFillingStationContactQuery, FillingStationContact?>
{
    public async Task<FillingStationContact?> Handle(GetFillingStationContactQuery query, CancellationToken ct = default) =>
        (await publicStations.All(ct)).FirstOrDefault(s => string.Equals(s.Slug, query.Slug, StringComparison.OrdinalIgnoreCase)) is { } station
            ? new FillingStationContact(station.Email, station.Phone, FillingStationRules.PhoneLinkOf(station.Phone))
            : null;
}
