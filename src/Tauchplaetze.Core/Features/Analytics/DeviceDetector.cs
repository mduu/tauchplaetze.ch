namespace Tauchplaetze.Core.Features.Analytics;

/// <summary>Handy, Tablet oder Desktop aus dem User-Agent. Ein iPad mit iPadOS meldet sich als Mac und zählt als Desktop.</summary>
internal static class DeviceDetector
{
    public static DeviceClass Detect(string? userAgent)
    {
        var agent = userAgent ?? "";
        if (Has(agent, "iPad") || Has(agent, "Tablet") || (Has(agent, "Android") && !Has(agent, "Mobile")))
        {
            return DeviceClass.Tablet;
        }

        return Has(agent, "Mobi") || Has(agent, "iPhone") || Has(agent, "iPod") || Has(agent, "Android") ? DeviceClass.Mobile : DeviceClass.Desktop;
    }

    private static bool Has(string agent, string word) => agent.Contains(word, StringComparison.OrdinalIgnoreCase);
}
