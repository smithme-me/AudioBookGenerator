using System.Text;

namespace AudioBookGenerator.Core.Analysis;

/// <summary>Checks that a quote is in the text. Models change quotation marks, dashes and capitals, so only letters and digits count.</summary>
public static class Quotes
{
    private const int FewestWords = 2;

    /// <summary>The form of the text that <see cref="IsIn"/> searches.</summary>
    public static string Normalize(string text)
    {
        var words = new StringBuilder(" ", text.Length + 2);
        foreach (char c in text)
        {
            if (char.IsLetterOrDigit(c))
            {
                words.Append(char.ToUpperInvariant(c));
            }
            else if (words[^1] != ' ')
            {
                words.Append(' ');
            }
        }

        return words[^1] == ' ' ? words.ToString() : words.Append(' ').ToString();
    }

    public static bool IsIn(string quote, string normalizedText)
    {
        string words = Normalize(quote);
        return words.Count(c => c == ' ') > FewestWords && normalizedText.Contains(words, StringComparison.Ordinal);
    }
}
