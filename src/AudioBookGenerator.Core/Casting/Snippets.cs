using System.Text.RegularExpressions;
using AudioBookGenerator.Core.Books;
using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Casting;

/// <summary>Cuts the parts of a chapter that are about one character.</summary>
/// <remarks>
/// Most sentences say "he" or "she" and not the name, so the paragraphs around a name are a part of the cut. A description
/// can be farther from the name, and has words that show it.
/// </remarks>
internal static partial class Snippets
{
    private const string Gap = "[...]";

    private const int MostWords = 2000;
    private const int Around = 1;
    private const int LooksAround = 12;
    private const int FirstMentions = 3;

    /// <summary>Null when the chapter does not name the character.</summary>
    public static Passage? Of(CastName character, BookCast cast, ChapterText chapter)
    {
        string[] paragraphs = [.. BookParts.Paragraphs(chapter.Text).SelectMany(p => BookParts.Shorten(p, MostWords / 2))];
        IReadOnlyList<int> mentions = Mentions.Of(character, cast, paragraphs);
        if (mentions.Count == 0)
        {
            return null;
        }

        var chosen = new SortedSet<int>();
        int words = 0;
        foreach (int position in InOrderOfUse(mentions, paragraphs, i => IsAboutOther(character, cast, paragraphs[i]))
            .Where(p => p >= 0 && p < paragraphs.Length))
        {
            int more = chosen.Contains(position) ? 0 : Prose.CountWords(paragraphs[position]);
            if (words + more <= MostWords)
            {
                chosen.Add(position);
                words += more;
            }
        }

        return BookParts.Create(chapter, character.Name + '\n', Join(chosen, paragraphs));
    }

    /// <summary>
    /// First how the chapter brings the character in, then the looks, and then the other mentions, spread over the chapter,
    /// because a long chapter has more of them than one question can hold.
    /// </summary>
    private static IEnumerable<int> InOrderOfUse(IReadOnlyList<int> mentions, string[] paragraphs, Predicate<int> isAboutOther)
    {
        int[] looks = [.. Enumerable.Range(0, paragraphs.Length).Where(i => Looks().IsMatch(paragraphs[i]))];
        IEnumerable<int> first = mentions.Take(FirstMentions).SelectMany(Near);
        IEnumerable<int> near = looks.Where(l => mentions.Any(m => Math.Abs(m - l) <= Around)).SelectMany(Near);
        IEnumerable<int> far = looks.Where(l => mentions.Any(m => Math.Abs(m - l) <= LooksAround) && !isAboutOther(l));

        return [.. first, .. near, .. far, .. Spread(mentions).SelectMany(Near)];
    }

    /// <summary>
    /// For creatures only: the feathers near the name of another bird are its own. People name each other all the time, so
    /// there a name says nothing about who has the looks.
    /// </summary>
    private static bool IsAboutOther(CastName character, BookCast cast, string paragraph)
    {
        CastName[] creatures = character.IsAnimal ? [.. Mentions.In(cast, paragraph).Where(c => c.IsAnimal)] : [];
        return creatures.Length > 0 && creatures.All(c => c.Name != character.Name);
    }

    private static IEnumerable<int> Near(int position) => Enumerable.Range(position - Around, (2 * Around) + 1);

    /// <summary>The middle one, then the middle of each half, and so on.</summary>
    private static IEnumerable<int> Spread(IReadOnlyList<int> positions)
    {
        var parts = new Queue<(int Start, int End)>([(0, positions.Count)]);
        while (parts.TryDequeue(out (int Start, int End) part))
        {
            if (part.Start < part.End)
            {
                int middle = (part.Start + part.End) / 2;
                yield return positions[middle];
                parts.Enqueue((part.Start, middle));
                parts.Enqueue((middle + 1, part.End));
            }
        }
    }

    private static IEnumerable<string> Join(SortedSet<int> chosen, string[] paragraphs)
    {
        int last = -1;
        foreach (int position in chosen)
        {
            if (position != last + 1)
            {
                yield return Gap;
            }

            yield return paragraphs[position];
            last = position;
        }
    }

    [GeneratedRegex(
        """
        \b(?:hair\w*|braid\w*|beard\w*|m[ou]+stache|eyes?|eyed|brows?|face|faced|cheek\w*|nose|chin|lips|skin\w*|pale|freckle\w*|wrinkle\w*
        |tall|short|slender|slim|stocky|stout|thin|plump|broad|shoulders?|muscle\w*|muscular|star|scars|scarred|tattoo\w*|limp|limped
        |wore|wearing|dressed|clad|tunic|cloak|coat|robes?|jacket|dress|shirt|trousers|boots|uniform|armou?r|harness|gloves?|jewel\w*|rings?
        |years\ old|handsome|pretty|beautiful|ugly|fur|furry|mane|tail|feather\w*|beak|talons?|claws?|wings?|scales|hooves|muzzle|paws?)\b
        """, RegexOptions.IgnoreCase | RegexOptions.IgnorePatternWhitespace)]
    private static partial Regex Looks();
}
