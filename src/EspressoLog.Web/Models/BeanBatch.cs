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
    public string? Notes { get; set; }
    public bool IsFinished { get; set; }
    public DateTime CreatedAt { get; set; }

    /// <summary>Aus dem Join; nicht persistiert.</summary>
    public int ShotCount { get; set; }

    /// <summary>Tage seit der Röstung – bezogen auf heute.</summary>
    public int? DaysOffRoast => DaysSinceRoast(DateOnly.FromDateTime(DateTime.Today));

    /// <summary>Tage zwischen Röstung und dem angegebenen Tag.</summary>
    public int? DaysSinceRoast(DateOnly day) =>
        RoastDate is null ? null : day.DayNumber - RoastDate.Value.DayNumber;

    /// <summary>"geröstet 03.08.2026" bzw. ein Ersatz, wenn kein Datum bekannt ist.</summary>
    public string Label => RoastDate is { } roasted
        ? $"geröstet {roasted:dd.MM.yyyy}"
        : "ohne Röstdatum";

    /// <summary>Label plus Alter und Status – für die Auswahlliste.</summary>
    public string DetailedLabel
    {
        get
        {
            var suffix = DaysOffRoast is { } days ? $" · Tag {days}" : string.Empty;
            return IsFinished ? $"{Label}{suffix} · leer" : $"{Label}{suffix}";
        }
    }
}
