using MudBlazor;

namespace EspressoLog.Web.Theme;

/// <summary>Warme Röst-/Crema-Palette, hell und dunkel.</summary>
public static class EspressoTheme
{
    /// <summary>
    /// Ein Eintrag pro Schriftfamilie – MudBlazor fügt die Anführungszeichen selbst hinzu.
    /// Der gesamte Stack in einem String würde als ein einziger (nicht existierender) Fontname enden.
    /// </summary>
    private static readonly string[] FontStack =
    [
        "Segoe UI Variable",
        "Segoe UI",
        "system-ui",
        "-apple-system",
        "Helvetica Neue",
        "Arial",
        "sans-serif"
    ];

    public static MudTheme Instance { get; } = new()
    {
        PaletteLight = new PaletteLight
        {
            Primary = "#8B5E3C",
            PrimaryContrastText = "#FFF8F2",
            Secondary = "#C08A3E",
            Tertiary = "#5E7A6B",
            Background = "#FAF6F1",
            BackgroundGray = "#F1E9E0",
            Surface = "#FFFFFF",
            AppbarBackground = "#3E2A20",
            AppbarText = "#F7EDE4",
            DrawerBackground = "#FFFDFB",
            DrawerText = "#3E2A20",
            DrawerIcon = "#8B5E3C",
            Success = "#4C8C4A",
            Warning = "#CE8A20",
            Error = "#C0453B",
            Info = "#3F6E8C",
            TextPrimary = "#2B1D16",
            TextSecondary = "#6E5A4E",
            ActionDefault = "#7A6357",
            Divider = "#E7DCD2",
            LinesDefault = "#E7DCD2",
            TableLines = "#EFE6DC"
        },
        PaletteDark = new PaletteDark
        {
            Primary = "#D9A066",
            PrimaryContrastText = "#241811",
            Secondary = "#E0B973",
            Tertiary = "#8FB3A0",
            Background = "#191310",
            BackgroundGray = "#221A15",
            Surface = "#241C17",
            AppbarBackground = "#241C17",
            AppbarText = "#F0E3D6",
            DrawerBackground = "#1F1814",
            DrawerText = "#E7D8C9",
            DrawerIcon = "#D9A066",
            Success = "#6FBB6C",
            Warning = "#E0A33C",
            Error = "#E2695E",
            Info = "#6FA3C4",
            TextPrimary = "#F2E7DC",
            TextSecondary = "#B5A294",
            ActionDefault = "#B5A294",
            Divider = "#3A2E26",
            LinesDefault = "#3A2E26",
            TableLines = "#332821"
        },
        LayoutProperties = new LayoutProperties
        {
            DefaultBorderRadius = "12px",
            DrawerWidthLeft = "248px"
        },
        Typography = new Typography
        {
            Default = new DefaultTypography { FontFamily = FontStack },
            H5 = new H5Typography { FontFamily = FontStack, FontWeight = "600" },
            H6 = new H6Typography { FontFamily = FontStack, FontWeight = "600" },
            Subtitle1 = new Subtitle1Typography { FontFamily = FontStack, FontWeight = "600" },
            Button = new ButtonTypography { FontFamily = FontStack, FontWeight = "600", TextTransform = "none" }
        }
    };
}
