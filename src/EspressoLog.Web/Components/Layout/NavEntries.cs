using Microsoft.AspNetCore.Components.Routing;
using MudBlazor;

namespace EspressoLog.Web.Components.Layout;

/// <summary>Eine Navigationsquelle für Drawer (Desktop) und Bottom-Nav (Mobil).</summary>
public sealed record NavEntry(string Href, string Label, string Icon, NavLinkMatch Match);

public static class NavEntries
{
    public static IReadOnlyList<NavEntry> All { get; } =
    [
        new("/", "Neuer Shot", Icons.Material.Filled.LocalCafe, NavLinkMatch.All),
        new("/verlauf", "Verlauf", Icons.Material.Filled.History, NavLinkMatch.Prefix),
        new("/bohnen", "Bohnen", Icons.Material.Filled.Grain, NavLinkMatch.Prefix),
        new("/auswertung", "Auswertung", Icons.Material.Filled.Insights, NavLinkMatch.Prefix)
    ];
}
