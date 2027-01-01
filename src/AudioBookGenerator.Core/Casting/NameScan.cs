using AudioBookGenerator.Core.Books;
using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Casting;

/// <summary>
/// Finds the names of a book without the model. A word that has its capital only at the start of a sentence is no name, and
/// a word that the book mostly writes in small letters is one only when it stands before names: a title.
/// </summary>
public static class NameScan
{
    private const int WordsOfALongBook = 30_000;
    private const int FewestUses = 3;
    private const int MostSamples = 5;
    private const int MostForms = 7;
    private const int LettersAround = 100;

    public static IReadOnlyList<NameUse> Find(IReadOnlyList<ChapterText> chapters)
    {
        string[] paragraphs = [.. chapters.SelectMany(c => BookParts.Paragraphs(c.Text))];
        IReadOnlyList<Token> tokens = Tokens.Of(paragraphs);
        int fewest = tokens.Count < WordsOfALongBook ? 1 : FewestUses;
        Dictionary<string, int> small = Count(tokens.Where(t => !t.HasCapital));
        Dictionary<string, int> capital = Count(tokens.Where(t => t is { HasCapital: true, IsStart: false }));
        HashSet<string> names = [.. capital.Where(c => c.Value >= fewest && c.Value > small.GetValueOrDefault(Small(c.Key)) * 2).Select(c => c.Key)];

        (Token First, Token Second)[] pairs = [.. Pairs(paragraphs, tokens)];
        Dictionary<string, int> titles = Count(pairs.Where(p => !p.First.IsStart && names.Contains(p.Second.Word)).Select(p => p.First));
        names.UnionWith(titles.Where(t => t.Value >= fewest).Select(t => t.Key));

        ILookup<string, string> before = pairs.Where(p => names.Contains(p.First.Word) && names.Contains(p.Second.Word))
            .ToLookup(p => p.Second.Word, p => p.First.Word, StringComparer.Ordinal);

        ILookup<string, string> forms = Forms(paragraphs, tokens, names);
        return [.. tokens.Where(t => t.HasCapital && names.Contains(t.Word)).GroupBy(t => t.Word, StringComparer.Ordinal)
            .Select(g => new NameUse(g.Key, g.Count(), MostUsed(forms[g.Key]), Count(before[g.Key]), Samples(paragraphs, [.. g])))
            .OrderByDescending(u => u.Count)];
    }

    private static Dictionary<string, int> Count(IEnumerable<Token> tokens) =>
        Count(tokens.Select(t => t.Word));

    private static Dictionary<string, int> Count(IEnumerable<string> words) =>
        words.CountBy(w => w, StringComparer.Ordinal).ToDictionary(StringComparer.Ordinal);

    private static string Small(string word) => word.ToLowerInvariant();

    private static IReadOnlyList<string> MostUsed(IEnumerable<string> forms) =>
        [.. forms.CountBy(f => f, StringComparer.Ordinal).OrderByDescending(f => f.Value).Take(MostForms).Select(f => f.Key)];

    /// <summary>Two words with a capital, with only a space or the full stop of a short form between them.</summary>
    private static IEnumerable<(Token First, Token Second)> Pairs(string[] paragraphs, IReadOnlyList<Token> tokens) =>
        tokens.Zip(tokens.Skip(1)).Where(p => p.First.HasCapital && p.Second.HasCapital)
            .Where(p => !p.Second.IsStart && AreTogether(paragraphs, p.First, p.Second));

    private static bool AreTogether(string[] paragraphs, Token first, Token second) =>
        first.Paragraph == second.Paragraph && paragraphs[first.Paragraph][first.End..second.Position] is " " or ". ";

    /// <summary>For each word of "Marshal Edric of Willow Hall", that whole name.</summary>
    private static ILookup<string, string> Forms(string[] paragraphs, IReadOnlyList<Token> tokens, HashSet<string> names)
    {
        var forms = new List<(string Word, string Form)>();
        var run = new List<Token>();
        foreach (Token token in tokens.Where(t => t.HasCapital))
        {
            bool isPart = names.Contains(token.Word) || !token.IsStart;
            bool isJoined = isPart && run.Count > 0 && IsNext(paragraphs, run[^1], token);
            if (!isJoined)
            {
                Close();
            }

            if (isPart)
            {
                run.Add(token);
            }
        }

        Close();
        return forms.ToLookup(f => f.Word, f => f.Form, StringComparer.Ordinal);

        void Close()
        {
            if (run.Count > 1)
            {
                string form = paragraphs[run[0].Paragraph][run[0].Position..run[^1].End];
                forms.AddRange(run.Select(t => (t.Word, form)));
            }

            run.Clear();
        }
    }

    private static bool IsNext(string[] paragraphs, Token last, Token token)
    {
        bool isInSentence = last.Paragraph == token.Paragraph && !token.IsStart;
        return isInSentence && paragraphs[last.Paragraph][last.End..token.Position] is " " or ". " or " of " or " of the ";
    }

    private static IReadOnlyList<string> Samples(string[] paragraphs, Token[] uses)
    {
        int count = Math.Min(uses.Length, MostSamples);
        return [.. Enumerable.Range(0, count).Select(i => uses[i * uses.Length / count]).Select(t => Around(paragraphs[t.Paragraph], t)).Distinct()];
    }

    private static string Around(string text, Token token)
    {
        int start = token.Position <= LettersAround ? 0 : text.IndexOf(' ', token.Position - LettersAround) + 1;
        int end = token.End + LettersAround >= text.Length ? text.Length : text.LastIndexOf(' ', token.End + LettersAround);
        return text[Math.Min(start, token.Position)..Math.Max(end, token.End)];
    }
}
