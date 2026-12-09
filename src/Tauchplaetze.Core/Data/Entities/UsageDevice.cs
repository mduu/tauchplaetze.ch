using Tauchplaetze.Core.Features.Analytics;

namespace Tauchplaetze.Core.Data.Entities;

/// <summary>Besucher pro Tag nach Geräteklasse.</summary>
internal class UsageDevice
{
    public DateOnly Date { get; set; }

    public DeviceClass Device { get; set; }

    public int Visitors { get; set; }
}
