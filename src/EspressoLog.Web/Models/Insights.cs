namespace EspressoLog.Web.Models;

/// <summary>Kennzahlen über alle Bezüge hinweg.</summary>
public sealed class LogOverview
{
    public int TotalShots { get; set; }
    public int ShotsLast7Days { get; set; }
    public int ShotsToday { get; set; }
    public decimal? AvgOverall { get; set; }
    public decimal? AvgRatio { get; set; }
    public decimal? AvgShotTime { get; set; }
    public int BeanCount { get; set; }
}

/// <summary>Auswertung pro Bohne inklusive des bestbewerteten Bezugs ("Sweet Spot").</summary>
public sealed class BeanStat
{
    public int BeanId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Roaster { get; set; }
    public int ShotCount { get; set; }
    public decimal? AvgOverall { get; set; }
    public DateTime LastBrewedAt { get; set; }

    public int? BestShotId { get; set; }
    public int? BestOverall { get; set; }
    public decimal? BestGrindSetting { get; set; }
    public decimal? BestDoseG { get; set; }
    public decimal? BestYieldG { get; set; }
    public int? BestShotTimeS { get; set; }
    public TempLevel? BestTempLevel { get; set; }
    public DateOnly? BestRoastDate { get; set; }
    public DateTime? BestBrewedAt { get; set; }

    public string DisplayName => string.IsNullOrWhiteSpace(Roaster) ? Name : $"{Roaster} – {Name}";

    public decimal? BestRatio =>
        BestDoseG is > 0 && BestYieldG is not null ? BestYieldG / BestDoseG : null;

    /// <summary>Tage nach Röstung, die der beste Bezug hatte – der Reifezustand gehört zum Sweet Spot.</summary>
    public int? BestDaysOffRoast => BestRoastDate is null || BestBrewedAt is null
        ? null
        : DateOnly.FromDateTime(BestBrewedAt.Value.Date).DayNumber - BestRoastDate.Value.DayNumber;
}

/// <summary>Ein Punkt der Bewertungs-Zeitreihe.</summary>
public sealed class RatingPoint
{
    public DateTime BrewedAt { get; set; }
    public int Overall { get; set; }
}
