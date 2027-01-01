using System.Globalization;

namespace AudioBookGenerator.ViewModels.Characters;

/// <summary>A place in a recording as a text, such as 1:23.4.</summary>
internal static class SoundTime
{
    public static string Format(double seconds)
    {
        double rounded = Math.Round(seconds, 1);
        int minutes = (int)(rounded / 60);
        return string.Create(CultureInfo.InvariantCulture, $"{minutes}:{rounded - (minutes * 60):00.0}");
    }

    /// <summary>Also takes only seconds, and a comma for the point. Null for a text that is no time.</summary>
    public static double? Parse(string? text)
    {
        string[] parts = (text ?? "").Replace(',', '.').Split(':');
        double total = 0;
        foreach (string part in parts)
        {
            const NumberStyles Style = NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite;
            if (!double.TryParse(part, Style, CultureInfo.InvariantCulture, out double value))
            {
                return null;
            }

            total = (total * 60) + value;
        }

        return parts.Length <= 2 && double.IsFinite(total) ? total : null;
    }
}
