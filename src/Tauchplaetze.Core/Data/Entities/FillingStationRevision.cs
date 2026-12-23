using Tauchplaetze.Core.Features.Editorial;

namespace Tauchplaetze.Core.Data.Entities;

internal class FillingStationRevision : Revision
{
    public Guid FillingStationId { get; set; }

    public RevisionOrigin Origin { get; set; }

    /// <summary>Preise und Zeiten sind mit dieser Version geprüft. Die Freigabe setzt <see cref="FillingStation.CheckedAt"/> auf den Tag der Version.</summary>
    public bool ConfirmsCheck { get; set; }
}
