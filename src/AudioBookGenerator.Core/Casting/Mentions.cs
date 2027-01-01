using AudioBookGenerator.Core.Books;
using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Casting;

/// <summary>Finds the paragraphs of a chapter that mean a character.</summary>
internal static class Mentions
{
    private const int MostTogether = 3;
    private const int LettersAround = 150;

    /// <summary>In a scene, "the captain" is a captain who was named at most this many paragraphs away.</summary>
    private const int SceneAround = 12;

    /// <summary>The positions of the paragraphs with a key of the character, or with a title when no other holder is nearer.</summary>
    public static IReadOnlyList<int> Of(CastName character, BookCast cast, IReadOnlyList<string> paragraphs)
    {
        List<int> named = Named(character, paragraphs);
        if (named.Count == 0 || character.Titles.Count == 0)
        {
            return named;
        }

        var found = new SortedSet<int>(named);
        foreach (string title in character.Titles)
        {
            CastName[] others = [.. cast.Characters.Where(c => c.Name != character.Name && c.Titles.Contains(title))];
            List<int> otherNamed = [.. others.SelectMany(o => Named(o, paragraphs))];
            for (int i = 0; i < paragraphs.Count; i++)
            {
                int distance = Distance(named, i);
                if (distance <= SceneAround && distance < Distance(otherNamed, i) && HasTitleAlone(paragraphs[i], title))
                {
                    found.Add(i);
                }
            }
        }

        return [.. found];
    }

    /// <summary>The characters that the text names.</summary>
    public static IEnumerable<CastName> In(BookCast cast, string text) => cast.Characters.Where(c => c.Keys.Any(k => PositionsOf(text, k).Any()));

    public static int CountOf(string text, string word) => PositionsOf(text, word).Count();

    /// <summary>Cuts of the text around the second name, from paragraphs that have both.</summary>
    public static IReadOnlyList<string> Together(IReadOnlyList<ChapterText> chapters, string first, string second) =>
    [
        .. chapters.SelectMany(c => BookParts.Paragraphs(c.Text)).Where(p => PositionsOf(p, first).Any() && PositionsOf(p, second).Any())
            .Take(MostTogether).Select(p => Around(p, PositionsOf(p, second).First())),
    ];

    private static string Around(string text, int position)
    {
        int start = Math.Max(0, position - LettersAround);
        return text[start..Math.Min(text.Length, position + LettersAround)];
    }

    private static List<int> Named(CastName character, IReadOnlyList<string> paragraphs) =>
        [.. Enumerable.Range(0, paragraphs.Count).Where(i => character.Keys.Any(k => PositionsOf(paragraphs[i], k).Any()))];

    private static int Distance(List<int> positions, int from) => positions.Count == 0 ? int.MaxValue : positions.Min(p => Math.Abs(p - from));

    /// <summary>"Captain" or "the captain", but not the title of a name, as in "Captain Greg".</summary>
    private static bool HasTitleAlone(string text, string title)
    {
        string small = "the " + title.ToLowerInvariant();
        return PositionsOf(text, title).Any(p => !IsBeforeName(text, p + title.Length))
            || PositionsOf(text, small).Any() || PositionsOf(text, "T" + small[1..]).Any();
    }

    private static bool IsBeforeName(string text, int end)
    {
        int next = end < text.Length && text[end] == '.' ? end + 1 : end;
        return next + 1 < text.Length && text[next] == ' ' && char.IsUpper(text[next + 1]);
    }

    /// <summary>Whole words only: "Mac" is not in "Machine".</summary>
    private static IEnumerable<int> PositionsOf(string text, string word)
    {
        for (int at = text.IndexOf(word, StringComparison.Ordinal); at >= 0; at = text.IndexOf(word, at + 1, StringComparison.Ordinal))
        {
            int end = at + word.Length;
            bool isStart = at == 0 || !char.IsLetter(text[at - 1]);
            bool isEnd = end == text.Length || !char.IsLetter(text[end]);
            if (isStart && isEnd)
            {
                yield return at;
            }
        }
    }
}
