namespace EspressoLog.Web.Models;

/// <summary>Ein einzelner Bezug: alle Parameter plus Bewertung.</summary>
public sealed class Shot
{
    public int Id { get; set; }

    /// <summary>Die verwendete Packung – darüber hängt der Bezug an der Bohne.</summary>
    public int BatchId { get; set; }

    /// <summary>Zeitpunkt des Bezugs (lokale Zeit; in der DB als timestamptz).</summary>
    public DateTime BrewedAt { get; set; } = DateTime.Now;

    /// <summary>
    /// Position auf der Philos-Skala (0–145, ein Klick = 6 µm). Nur der Startwert für den
    /// allerersten Bezug – danach wird immer vom letzten Shot der Bohne übernommen.
    /// </summary>
    public decimal GrindSetting { get; set; } = 3.5m;

    /// <summary>Einwaage in Gramm.</summary>
    public decimal DoseG { get; set; } = 18m;

    /// <summary>Auswaage in Gramm.</summary>
    public decimal YieldG { get; set; } = 36m;

    /// <summary>Bezugszeit in Sekunden ab Pumpenstart.</summary>
    public int ShotTimeS { get; set; } = 27;

    /// <summary>Preinfusion in Sekunden, in der Bezugszeit enthalten; 0 = ohne Preinfusion.</summary>
    public int PreinfusionS { get; set; }

    public TempLevel TempLevel { get; set; } = TempLevel.One;

    /// <summary>Welcher Siebträger im Einsatz war.</summary>
    public Portafilter Portafilter { get; set; } = Portafilter.DoubleSpout;

    /// <summary>Ob der Bezug Channeling zeigte (Spritzer, ungleichmäßiger Fluss).</summary>
    public bool Channeling { get; set; }

    public int? Acidity { get; set; }
    public int? Bitterness { get; set; }
    public int? Body { get; set; }
    public int? Overall { get; set; }

    public string? Notes { get; set; }
    public string? NextAdjustment { get; set; }
    public bool IsFavorite { get; set; }

    /// <summary>Aus dem Join über die Packung; nicht persistiert.</summary>
    public int BeanId { get; set; }

    /// <summary>Aus dem Join; nicht persistiert.</summary>
    public string BeanName { get; set; } = string.Empty;

    /// <summary>Röstdatum der verwendeten Packung; aus dem Join, nicht persistiert.</summary>
    public DateOnly? RoastDate { get; set; }

    /// <summary>Preis der verwendeten Packung; aus dem Join, nicht persistiert.</summary>
    public decimal? BatchPriceEur { get; set; }

    /// <summary>Füllmenge der verwendeten Packung; aus dem Join, nicht persistiert.</summary>
    public decimal? BatchWeightG { get; set; }

    /// <summary>Auswaage ÷ Einwaage – berechnet sich wie die graue Spalte im Excel selbst.</summary>
    public decimal Ratio => DoseG > 0 ? YieldG / DoseG : 0m;

    /// <summary>Was die Einwaage dieses Bezugs gekostet hat – sofern die Packung Preis und Füllmenge kennt.</summary>
    public decimal? CostEur => BatchPriceEur is { } price && BatchWeightG is > 0
        ? price / BatchWeightG.Value * DoseG
        : null;

    /// <summary>Fließrate in g/s – nützlich, um Kanalbildung zu erkennen.</summary>
    public decimal FlowRate => ShotTimeS > 0 ? YieldG / ShotTimeS : 0m;

    /// <summary>Tage nach Röstung <em>zum Zeitpunkt des Bezugs</em> – nicht bezogen auf heute.</summary>
    public int? DaysOffRoast => RoastDate is null
        ? null
        : DateOnly.FromDateTime(BrewedAt.Date).DayNumber - RoastDate.Value.DayNumber;

    /// <summary>Kopie für einen neuen Bezug: Parameter übernehmen, Bewertung zurücksetzen.</summary>
    public Shot AsTemplate() => new()
    {
        BatchId = BatchId,
        BeanId = BeanId,
        BeanName = BeanName,
        RoastDate = RoastDate,
        BatchPriceEur = BatchPriceEur,
        BatchWeightG = BatchWeightG,
        BrewedAt = DateTime.Now,
        GrindSetting = GrindSetting,
        DoseG = DoseG,
        YieldG = YieldG,
        ShotTimeS = ShotTimeS,
        PreinfusionS = PreinfusionS,
        TempLevel = TempLevel,
        Portafilter = Portafilter
    };
}
