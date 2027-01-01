using AudioBookGenerator.Core.Analysis;
using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Casting;

/// <summary>Finds the chapters of each character in the lists of the books.</summary>
public static class NamedCharacters
{
    // Shares of the uses of the most named character, and of all chapters. Both count: a character of one long scene has many
    // uses in few chapters, and a god in the curses of all others has few uses in many chapters.
    private const double UsesOfMain = 0.15;
    private const double ChaptersOfMain = 0.1;
    private const double UsesOfSide = 0.03;
    private const double ChaptersOfSide = 0.03;

    /// <summary>In the order of <see cref="SeriesCast"/>. In each book, only the words of that book count.</summary>
    public static IReadOnlyList<NamedCharacter> Of(IReadOnlyList<(BookChapters Book, BookCast Cast)> books)
    {
        ILookup<CastName, ChapterRef> found = books.SelectMany(b => ChaptersOf(b.Book, b.Cast)).ToLookup(f => f.Name, f => f.Chapter);
        IReadOnlyList<CastName> cast = SeriesCast.Join([.. books.Select(b => b.Cast)]);
        double chapters = books.Sum(b => b.Book.Chapters.Count);
        return [.. cast.Select(NamedOf)];

        NamedCharacter NamedOf(CastName name)
        {
            HashSet<ChapterRef> own = ChaptersOf(name.Keys, found);
            return new NamedCharacter(name, own, ImportanceOf((double)name.Count / cast[0].Count, own.Count / chapters, own.Count > 1));
        }
    }

    private static Importance ImportanceOf(double uses, double chapters, bool comesBack)
    {
        if (uses >= UsesOfMain && chapters >= ChaptersOfMain)
        {
            return Importance.Main;
        }

        if (uses >= UsesOfSide && chapters >= ChaptersOfSide)
        {
            return Importance.Side;
        }

        return comesBack ? Importance.Minor : Importance.OneOff;
    }

    private static IEnumerable<(CastName Name, ChapterRef Chapter)> ChaptersOf(BookChapters book, BookCast cast) =>
        book.Chapters.SelectMany(c => Mentions.In(cast, c.Text).Select(n => (n, new ChapterRef(book.Book.Title, c.Title))));

    /// <summary>A joined character has all words that it has in each of the books.</summary>
    private static HashSet<ChapterRef> ChaptersOf(IReadOnlyList<string> keys, ILookup<CastName, ChapterRef> found) =>
        [.. found.Where(f => !f.Key.Keys.Except(keys).Any()).SelectMany(f => f)];
}
