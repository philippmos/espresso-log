using EspressoLog.Web.Models;

namespace EspressoLog.Web.Services;

public enum AdviceKind
{
    Good,
    Info,
    Warning
}

/// <param name="Kind">Wie dringend der Hinweis ist.</param>
/// <param name="Headline">Beobachtung, z. B. "Läuft zu schnell (21 s)".</param>
/// <param name="Action">Konkrete Empfehlung für den nächsten Bezug.</param>
public sealed record Advice(AdviceKind Kind, string Headline, string Action);

public sealed record DialInResult(AdviceKind Kind, string Verdict, IReadOnlyList<Advice> Items);

/// <summary>
/// Übersetzt die Parameter eines Bezugs in Handlungsempfehlungen –
/// die Regeln stammen 1:1 aus dem "Dial-In Spickzettel" des Excel-Logs.
/// </summary>
public static class DialInAdvisor
{
    public const decimal RatioTargetMin = 1.8m;
    public const decimal RatioTargetMax = 2.5m;
    public const int TimeTargetMin = 25;
    public const int TimeTargetMax = 30;

    /// <summary>Skalenende des Philos-Mahlrads – bei 0 und 145 sitzt je eine Sperre.</summary>
    public const decimal GrindScaleMax = 145m;

    /// <summary>Ein Rastpunkt am Philos entspricht 6 µm Mahlspaltbreite.</summary>
    public const int MicronsPerClick = 6;

    private const int TimeHardMin = 22;
    private const int TimeHardMax = 34;
    private const decimal RatioHardMin = 1.6m;
    private const decimal RatioHardMax = 2.7m;

    public static DialInResult Evaluate(Shot shot)
    {
        var items = new List<Advice>();

        AddTimeAdvice(shot, items);
        AddRatioAdvice(shot, items);
        AddTasteAdvice(shot, items);

        var kind = items.Count == 0 ? AdviceKind.Good : items.Max(i => i.Kind);

        if (items.Count == 0)
        {
            items.Add(new Advice(
                AdviceKind.Good,
                "Alles im Zielfenster",
                "Einstellung notieren und so beibehalten."));
        }
        else if (kind is not AdviceKind.Good && items.Count > 1)
        {
            items.Add(new Advice(
                AdviceKind.Info,
                "Nur eine Sache ändern",
                "Sonst weißt du beim nächsten Bezug nicht, was gewirkt hat."));
        }

        return new DialInResult(kind, Verdict(kind, items), items);
    }

    private static void AddTimeAdvice(Shot shot, List<Advice> items)
    {
        var t = shot.ShotTimeS;

        if (t < TimeHardMin)
        {
            items.Add(new Advice(AdviceKind.Warning,
                $"Läuft zu schnell ({t} s)",
                $"Unterextrahiert – {Finer(shot.GrindSetting, 2)}"));
        }
        else if (t < TimeTargetMin)
        {
            items.Add(new Advice(AdviceKind.Info,
                $"Etwas flott ({t} s)",
                Finer(shot.GrindSetting, 1)));
        }
        else if (t > TimeHardMax)
        {
            items.Add(new Advice(AdviceKind.Warning,
                $"Läuft zu zäh ({t} s)",
                $"Überextrahiert – {Coarser(shot.GrindSetting, 2)}"));
        }
        else if (t > TimeTargetMax)
        {
            items.Add(new Advice(AdviceKind.Info,
                $"Etwas zäh ({t} s)",
                Coarser(shot.GrindSetting, 1)));
        }
    }

    private static void AddRatioAdvice(Shot shot, List<Advice> items)
    {
        var ratio = shot.Ratio;
        if (ratio <= 0)
        {
            return;
        }

        if (ratio < RatioHardMin)
        {
            items.Add(new Advice(AdviceKind.Warning,
                $"Ratio {ratio:0.00} – sehr konzentriert",
                $"Auswaage erhöhen Richtung {shot.DoseG * 2m:0.#} g (Ratio 2,0)."));
        }
        else if (ratio < RatioTargetMin)
        {
            items.Add(new Advice(AdviceKind.Info,
                $"Ratio {ratio:0.00} – knapp unter dem Zielband",
                $"Bei zu intensivem Ergebnis Auswaage Richtung {shot.DoseG * 2m:0.#} g erhöhen."));
        }
        else if (ratio > RatioHardMax)
        {
            items.Add(new Advice(AdviceKind.Warning,
                $"Ratio {ratio:0.00} – sehr verdünnt",
                $"Auswaage senken Richtung {shot.DoseG * 2m:0.#} g (Ratio 2,0)."));
        }
        else if (ratio > RatioTargetMax)
        {
            items.Add(new Advice(AdviceKind.Info,
                $"Ratio {ratio:0.00} – knapp über dem Zielband",
                $"Bei zu wässrigem Ergebnis Auswaage Richtung {shot.DoseG * 1.8m:0.#} g senken."));
        }
    }

    private static void AddTasteAdvice(Shot shot, List<Advice> items)
    {
        var timeIsFine = shot.ShotTimeS is >= TimeTargetMin and <= TimeTargetMax;
        var ratioIsFine = shot.Ratio >= RatioTargetMin && shot.Ratio <= RatioTargetMax;

        // Solange Zeit und Ratio stimmen, ist nicht der Mahlgrad das Problem,
        // sondern die Extraktionstemperatur – dann ist sie der nächste Hebel.
        var geometryIsFine = timeIsFine && ratioIsFine;

        if (shot.Acidity is >= 4 && shot.Bitterness is <= 2)
        {
            items.Add(geometryIsFine
                ? BrewHotter(shot, "Sauer trotz passender Zeit und Ratio")
                : new Advice(AdviceKind.Warning, "Sauer und dünn",
                    $"Klassisch unterextrahiert – {Finer(shot.GrindSetting, 2)}"));
        }
        else if (shot.Bitterness is >= 4)
        {
            items.Add(geometryIsFine
                ? BrewCooler(shot, "Bitter trotz passender Zeit und Ratio")
                : new Advice(AdviceKind.Warning, "Bitter und trocken",
                    $"Klassisch überextrahiert – {Coarser(shot.GrindSetting, 2)}"));
        }

        if (shot.Body is <= 2 && timeIsFine && shot.Ratio > RatioTargetMin)
        {
            items.Add(new Advice(AdviceKind.Info,
                "Wenig Körper trotz guter Bezugszeit",
                $"Auswaage senken Richtung {shot.DoseG * 1.8m:0.#} g (Ratio 1,8)."));
        }
    }

    private static Advice BrewHotter(Shot shot, string headline) =>
        shot.TempLevel.Warmer() is { } warmer
            ? new Advice(AdviceKind.Info, headline,
                $"Mahlgrad sitzt – heißer brühen: {warmer.ToLongLabel()}.")
            : new Advice(AdviceKind.Info, headline,
                $"Schon auf {shot.TempLevel.ToLongLabel()} – höher geht nicht, "
                + $"also {FinerPhrase(shot.GrindSetting, 1)} oder die Auswaage erhöhen.");

    private static Advice BrewCooler(Shot shot, string headline) =>
        shot.TempLevel.Cooler() is { } cooler
            ? new Advice(AdviceKind.Info, headline,
                $"Mahlgrad sitzt – kühler brühen: {cooler.ToLongLabel()}.")
            : new Advice(AdviceKind.Info, headline,
                $"Schon auf {shot.TempLevel.ToLongLabel()} – tiefer geht nicht, "
                + $"also {CoarserPhrase(shot.GrindSetting, 1)} oder die Auswaage senken.");

    private static string Verdict(AdviceKind kind, IReadOnlyList<Advice> items) =>
        kind == AdviceKind.Good ? "Im Zielfenster" : items[0].Headline;

    private static string Finer(decimal grind, int clicks) => $"{FinerPhrase(grind, clicks)}.";

    private static string Coarser(decimal grind, int clicks) => $"{CoarserPhrase(grind, clicks)}.";

    private static string FinerPhrase(decimal grind, int clicks) =>
        $"{Clicks(clicks)} feiner mahlen (Mahlgrad {Target(grind, -clicks)})";

    private static string CoarserPhrase(decimal grind, int clicks) =>
        $"{Clicks(clicks)} gröber mahlen (Mahlgrad {Target(grind, +clicks)})";

    private static string Clicks(int clicks) =>
        clicks == 1 ? "1 Klick" : $"{clicks} Klicks";

    /// <summary>Zielwert auf der Philos-Skala – bleibt innerhalb der Sperren bei 0 und 145.</summary>
    private static string Target(decimal grind, int clicks) =>
        Math.Clamp(grind + clicks, 0m, GrindScaleMax).ToString("0.#");
}
