namespace EspressoLog.Web.Models;

/// <summary>
/// Welcher Siebträger im Einsatz war. Der bodenlose macht die Extraktion sichtbar
/// und damit Channeling überhaupt erst erkennbar.
/// </summary>
public enum Portafilter : short
{
    /// <summary>Klassischer Siebträger mit zwei Ausläufen.</summary>
    DoubleSpout = 0,

    /// <summary>Bodenloser Siebträger – freier Blick auf den Puck.</summary>
    Bottomless = 1
}

public static class PortafilterExtensions
{
    public static IReadOnlyList<Portafilter> All { get; } =
        [Portafilter.DoubleSpout, Portafilter.Bottomless];

    public static string ToName(this Portafilter portafilter) => portafilter switch
    {
        Portafilter.DoubleSpout => "Doppelauslauf",
        Portafilter.Bottomless => "Bodenlos",
        _ => "?"
    };
}
