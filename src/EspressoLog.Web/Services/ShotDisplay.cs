using EspressoLog.Web.Models;
using MudBlazor;

namespace EspressoLog.Web.Services;

/// <summary>Kleine Darstellungs-Helfer, die sich mehrere Seiten teilen.</summary>
public static class ShotDisplay
{
    public static Color RatioColor(decimal ratio) => ratio switch
    {
        <= 0 => Color.Default,
        >= DialInAdvisor.RatioTargetMin and <= DialInAdvisor.RatioTargetMax => Color.Success,
        >= 1.6m and <= 2.7m => Color.Warning,
        _ => Color.Error
    };

    public static Color TimeColor(int seconds) => seconds switch
    {
        >= DialInAdvisor.TimeTargetMin and <= DialInAdvisor.TimeTargetMax => Color.Success,
        >= 22 and <= 34 => Color.Warning,
        _ => Color.Error
    };

    public static Color OverallColor(int? overall) => overall switch
    {
        null or 0 => Color.Default,
        >= 8 => Color.Success,
        >= 6 => Color.Warning,
        _ => Color.Error
    };

    public static Severity ToSeverity(AdviceKind kind) => kind switch
    {
        AdviceKind.Good => Severity.Success,
        AdviceKind.Warning => Severity.Warning,
        _ => Severity.Info
    };

    public static string Icon(AdviceKind kind) => kind switch
    {
        AdviceKind.Good => Icons.Material.Filled.CheckCircle,
        AdviceKind.Warning => Icons.Material.Filled.Warning,
        _ => Icons.Material.Filled.Lightbulb
    };

    /// <summary>"gerade eben", "vor 3 Std.", "gestern", sonst das Datum.</summary>
    public static string Relative(DateTime value)
    {
        var delta = DateTime.Now - value;

        return delta switch
        {
            { TotalMinutes: < 2 } => "gerade eben",
            { TotalMinutes: < 60 } => $"vor {(int)delta.TotalMinutes} Min.",
            { TotalHours: < 24 } when value.Date == DateTime.Today => $"vor {(int)delta.TotalHours} Std.",
            _ when value.Date == DateTime.Today.AddDays(-1) => $"gestern, {value:HH:mm} Uhr",
            { TotalDays: < 7 } => $"vor {(int)delta.TotalDays} Tagen",
            _ => value.ToString("dd.MM.yyyy")
        };
    }

    /// <summary>Kompakte Parameterzeile, z. B. "3,5 · 18,0→38,0 g · 28 s · Stufe I".</summary>
    public static string Compact(Shot shot) =>
        $"{shot.GrindSetting:0.#} · {shot.DoseG:0.0}→{shot.YieldG:0.0} g · {shot.ShotTimeS} s · Stufe {shot.TempLevel.ToDisplay()}";
}
