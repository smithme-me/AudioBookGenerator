using System.Text.RegularExpressions;

namespace AudioBookGenerator.Core.Casting;

/// <summary>Cuts text into words, and finds the ones at the start of a sentence.</summary>
internal static partial class Tokens
{
    private const int LongestShortForm = 5;
    private const int FewestShortForms = 3;
    private const double Nearly = 0.8;

    public static IReadOnlyList<Token> Of(IReadOnlyList<string> paragraphs)
    {
        HashSet<string> shortForms = ShortForms(paragraphs);
        return [.. paragraphs.SelectMany((text, i) => Word().Matches(text).Select(m =>
            new Token(m.Value, i, m.Index, m.Index + m.Length, IsStart(text, m.Index, shortForms))))];
    }

    /// <summary>
    /// "Cpt." and "Mr." nearly always have their full stop, and a name at the end of a sentence has it only at times. So the
    /// book itself shows the short forms.
    /// </summary>
    private static HashSet<string> ShortForms(IReadOnlyList<string> paragraphs)
    {
        var counts = new Dictionary<string, (int All, int WithStop)>(StringComparer.Ordinal);
        foreach (string text in paragraphs)
        {
            foreach (Match match in Word().Matches(text))
            {
                int end = match.Index + match.Length;
                if (match.Length <= LongestShortForm && char.IsUpper(match.Value[0]))
                {
                    (int all, int withStop) = counts.GetValueOrDefault(match.Value);
                    bool isBeforeName = end + 2 < text.Length && text[end..(end + 2)] == ". " && char.IsUpper(text[end + 2]);
                    counts[match.Value] = (all + 1, withStop + (isBeforeName ? 1 : 0));
                }
            }
        }

        return [.. counts.Where(c => c.Value.All >= FewestShortForms && c.Value.WithStop >= c.Value.All * Nearly).Select(c => c.Key)];
    }

    private static bool IsStart(string text, int position, HashSet<string> shortForms)
    {
        int last = position - 1;
        while (last >= 0 && char.IsWhiteSpace(text[last]))
        {
            last--;
        }

        if (last < 0)
        {
            return true;
        }

        char mark = text[last];
        if (mark == '.')
        {
            return !shortForms.Contains(LastWord().Match(text, 0, last).Value);
        }

        // In: "Go," Malin said. The quote before the name ended with a comma, so the sentence goes on.
        bool isAfterQuote = last > 0 && last < position - 1 && text[last - 1] == ',';
        bool isInSentence = char.IsLetterOrDigit(mark) || mark is ',' or ';' || isAfterQuote;
        return !isInSentence;
    }

    // The end of "Malin's", "he'd" and "I'll" is not a part of the word, but "O'Brien" is one word.
    [GeneratedRegex(@"\p{L}+(?:['’-](?!(?:s|d|ll|ve|re|m|t)\b)\p{L}+)*")]
    private static partial Regex Word();

    [GeneratedRegex(@"\p{L}+$")]
    private static partial Regex LastWord();
}
