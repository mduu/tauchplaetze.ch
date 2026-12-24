using Tauchplaetze.Web.Features.Editorial;

namespace Tauchplaetze.Web.Components.Design;

/// <summary>Wintertheme «Erster Schnee» (`design-system.md`). Es gilt jedes Jahr vom 1. Dezember bis Ende Februar (Schweizer Zeit).</summary>
internal static class WinterTheme
{
    public static bool IsActive(TimeProvider time) => SwissClock.Today(time).Month is 12 or 1 or 2;
}
