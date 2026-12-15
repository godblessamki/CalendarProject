namespace CalendarApp.Application.Common;

/// <summary>Picks a readable text color for a user-chosen background color (hex, e.g. <c>#3366FF</c>).</summary>
public static class ColorContrast
{
    public const string Light = "#FFFFFF";
    public const string Dark = "#1A1033";

    /// <summary>White on dark backgrounds, dark on light ones (WCAG relative luminance, threshold at the contrast crossover).</summary>
    public static string TextColorFor(string? hexBackground)
    {
        if (!TryParse(hexBackground, out var r, out var g, out var b))
        {
            return Light;
        }

        var luminance = 0.2126 * Linearize(r) + 0.7152 * Linearize(g) + 0.0722 * Linearize(b);
        // Contrast with white = 1.05 / (L + .05); with the dark text (L ~ .012) = (L + .05) / .062. Equal at L ~ .18.
        return luminance > 0.18 ? Dark : Light;
    }

    private static double Linearize(int channel)
    {
        var c = channel / 255.0;
        return c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
    }

    private static bool TryParse(string? hex, out int r, out int g, out int b)
    {
        r = g = b = 0;
        if (string.IsNullOrWhiteSpace(hex))
        {
            return false;
        }

        var value = hex.Trim().TrimStart('#');
        if (value.Length == 3)
        {
            value = string.Concat(value.Select(c => $"{c}{c}"));
        }

        return value.Length == 6
            && int.TryParse(value.AsSpan(0, 2), System.Globalization.NumberStyles.HexNumber, null, out r)
            && int.TryParse(value.AsSpan(2, 2), System.Globalization.NumberStyles.HexNumber, null, out g)
            && int.TryParse(value.AsSpan(4, 2), System.Globalization.NumberStyles.HexNumber, null, out b);
    }
}
