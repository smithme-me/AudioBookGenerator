using System.Globalization;

namespace AudioBookGenerator.Core.Books;

/// <summary>Reads the number of a chapter: "21", "21." or "Twenty-One".</summary>
internal static class NumberWords
{
    private static readonly string[] s_ones =
    [
        "ZERO", "ONE", "TWO", "THREE", "FOUR", "FIVE", "SIX", "SEVEN", "EIGHT", "NINE", "TEN", "ELEVEN", "TWELVE", "THIRTEEN", "FOURTEEN",
        "FIFTEEN", "SIXTEEN", "SEVENTEEN", "EIGHTEEN", "NINETEEN",
    ];

    private static readonly string[] s_tens = ["TWENTY", "THIRTY", "FORTY", "FIFTY", "SIXTY", "SEVENTY", "EIGHTY", "NINETY"];

    /// <summary>Null for all other text.</summary>
    public static int? Read(string text)
    {
        string trimmed = text.TrimEnd('.');
        if (int.TryParse(trimmed, NumberStyles.None, CultureInfo.InvariantCulture, out int number))
        {
            return number;
        }

        string[] words = trimmed.ToUpperInvariant().Replace('-', ' ').Split(' ');
        int ones = Array.IndexOf(s_ones, words[^1]);
        int tens = (Array.IndexOf(s_tens, words[0]) + 2) * 10;
        return words.Length switch
        {
            1 when ones > 0 => ones,
            1 when tens > 10 => tens,
            2 when tens > 10 && ones is > 0 and < 10 => tens + ones,
            _ => null,
        };
    }
}
