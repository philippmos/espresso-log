namespace EspressoLog.Web.Models;

/// <summary>
/// Eine gekaufte Packung einer Bohne. Beim Nachkauf derselben Sorte entsteht eine
/// neue Packung mit eigenem Röstdatum – die Bohne und damit ihr Verlauf bleibt bestehen.
/// </summary>
public sealed class BeanBatch
{
    public int Id { get; set; }
    public int BeanId { get; set; }
    public DateOnly? RoastDate { get; set; }
    public decimal? WeightG { get; set; }
    public decimal? PriceEur { get; set; }
    public string? Notes { get; set; }
    public bool IsFinished { get; set; }
    public DateTime CreatedAt { get; set; }

    /// <summary>Aus dem Join; nicht persistiert.</summary>
    public int ShotCount { get; set; }

    /// <summary>Summe der Einwaagen aller Bezüge dieser Packung; aus dem Join, nicht persistiert.</summary>
    public decimal UsedG { get; set; }

    /// <summary>
    /// Füllmenge minus verbrauchter Einwaagen, nie negativ. Purge-Verluste kennt der Log nicht –
    /// die echte Restmenge ist also eher etwas kleiner, daher überall das „~“ in der Anzeige.
    /// </summary>
    public decimal? RemainingG => WeightG is { } weight ? Math.Max(0m, weight - UsedG) : null;

    /// <summary>Durchschnittliche Einwaage der bisherigen Bezüge dieser Packung.</summary>
    public decimal? AvgDoseG => ShotCount > 0 && UsedG > 0 ? UsedG / ShotCount : null;

    /// <summary>Wie viele Bezüge mit dieser Einwaage noch in der Packung stecken.</summary>
    public int? ShotsLeft(decimal doseG) =>
        RemainingG is { } remaining && doseG > 0 ? (int)(remaining / doseG) : null;

    /// <summary>Preis je Gramm – nur berechenbar, wenn Preis und Füllmenge bekannt sind.</summary>
    public decimal? PricePerGram =>
        PriceEur is { } price && WeightG is > 0 ? price / WeightG.Value : null;

    /// <summary>Tage seit der Röstung – bezogen auf heute.</summary>
    public int? DaysOffRoast => DaysSinceRoast(DateOnly.FromDateTime(DateTime.Today));

    /// <summary>Tage zwischen Röstung und dem angegebenen Tag.</summary>
    public int? DaysSinceRoast(DateOnly day) =>
        RoastDate is null ? null : day.DayNumber - RoastDate.Value.DayNumber;

    /// <summary>"geröstet 03.08.2026" bzw. ein Ersatz, wenn kein Datum bekannt ist.</summary>
    public string Label => RoastDate is { } roasted
        ? $"geröstet {roasted:dd.MM.yyyy}"
        : "ohne Röstdatum";

    /// <summary>Label plus Alter, Restmenge und Status – für die Auswahlliste.</summary>
    public string DetailedLabel
    {
        get
        {
            var suffix = DaysOffRoast is { } days ? $" · Tag {days}" : string.Empty;
            if (IsFinished)
            {
                return $"{Label}{suffix} · leer";
            }

            var remaining = RemainingG is { } rest ? $" · noch ~{rest:0} g" : string.Empty;
            return $"{Label}{suffix}{remaining}";
        }
    }
}
