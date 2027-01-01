using System.Text.RegularExpressions;

namespace AudioBookGenerator.Core.Audiobooks;

public static partial class Sentences
{
    /// <summary>The speech model loses its voice in a long text, so a line is cut after sentences, or else after a word.</summary>
    public static IReadOnlyList<string> Cut(string text, int mostLetters)
    {
        var pieces = new List<string>();
        foreach (string sentence in End().Split(text).SelectMany(s => CutWords(s, mostLetters)))
        {
            if (pieces.Count > 0 && pieces[^1].Length + 1 + sentence.Length <= mostLetters)
            {
                pieces[^1] = $"{pieces[^1]} {sentence}";
            }
            else
            {
                pieces.Add(sentence);
            }
        }

        return pieces;
    }

    private static IEnumerable<string> CutWords(string sentence, int mostLetters)
    {
        string rest = sentence.Trim();
        while (rest.Length > mostLetters)
        {
            int comma = rest.LastIndexOfAny([',', ';', ':', '\u2014'], mostLetters - 1);
            int space = rest.LastIndexOf(' ', mostLetters - 1);

            int end = (comma, space) switch
            {
                ( > 0, _) => comma + 1,
                (_, > 0) => space,
                _ => mostLetters,
            };

            yield return rest[..end];
            rest = rest[end..].Trim();
        }

        if (rest.Length > 0)
        {
            yield return rest;
        }
    }

    [GeneratedRegex(@"(?<=[.!?\u2026][\u201d\u2019""']?)\s+(?=\P{Ll})")]
    private static partial Regex End();
}
