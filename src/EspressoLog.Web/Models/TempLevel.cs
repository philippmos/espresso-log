namespace EspressoLog.Web.Models;

/// <summary>
/// Temperaturstufe. Der 3-Positionen-Schalter hinter der Abtropfschale
/// (an der X3 die Temperaturtaste) wählt zwischen Warm, Hot und Extra hot.
/// Werte und Geschmacksbeschreibung stammen aus der Lelit-Bedienungsanleitung.
/// </summary>
public enum TempLevel : short
{
    /// <summary>Warm – 90 °C.</summary>
    Zero = 0,

    /// <summary>Hot – 92 °C.</summary>
    One = 1,

    /// <summary>Extra hot – 94 °C.</summary>
    Two = 2
}

public static class TempLevelExtensions
{
    public static IReadOnlyList<TempLevel> All { get; } =
        [TempLevel.Zero, TempLevel.One, TempLevel.Two];

    /// <summary>Die Beschriftung an der Maschine.</summary>
    public static string ToDisplay(this TempLevel level) => level switch
    {
        TempLevel.Zero => "0",
        TempLevel.One => "I",
        TempLevel.Two => "II",
        _ => "?"
    };

    /// <summary>Lelits Bezeichnung der Stufe.</summary>
    public static string ToName(this TempLevel level) => level switch
    {
        TempLevel.Zero => "Warm",
        TempLevel.One => "Hot",
        TempLevel.Two => "Extra hot",
        _ => "?"
    };

    /// <summary>Brühtemperatur laut Hersteller.</summary>
    public static int ToCelsius(this TempLevel level) => level switch
    {
        TempLevel.Zero => 90,
        TempLevel.One => 92,
        TempLevel.Two => 94,
        _ => 0
    };

    /// <summary>Wofür Lelit die Stufe empfiehlt.</summary>
    public static string ToRoastHint(this TempLevel level) => level switch
    {
        TempLevel.Zero => "dunkle Röstung · Schokolade, viel Körper",
        TempLevel.One => "mittlere Röstung · ausgewogen, nussig",
        TempLevel.Two => "helle Röstung · fruchtig, säurebetont",
        _ => string.Empty
    };

    /// <summary>Nächsthöhere Stufe, sofern es eine gibt.</summary>
    public static TempLevel? Warmer(this TempLevel level) =>
        level == TempLevel.Two ? null : level + 1;

    /// <summary>Nächstniedrigere Stufe, sofern es eine gibt.</summary>
    public static TempLevel? Cooler(this TempLevel level) =>
        level == TempLevel.Zero ? null : level - 1;

    /// <summary>"Stufe II (Extra hot, 94 °C)".</summary>
    public static string ToLongLabel(this TempLevel level) =>
        $"Stufe {level.ToDisplay()} ({level.ToName()}, {level.ToCelsius()} °C)";
}
