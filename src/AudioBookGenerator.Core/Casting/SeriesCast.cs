using AudioBookGenerator.Core.Characters;
using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Casting;

/// <summary>The characters of several books in one list, and the user's corrections of that list.</summary>
public static class SeriesCast
{
    /// <summary>The most used first. Two characters of one book stay two, also when a name in another book fits both.</summary>
    public static IReadOnlyList<CastName> Join(IReadOnlyList<BookCast> casts) =>
        [.. GroupsOf(casts).Select(g => g.Join()).OrderByDescending(c => c.Count)];

    /// <summary>True for "Ollie Barnes" and "Oliver Barnes": the user probably wants to compare these.</summary>
    public static bool ShareAWord(CastName first, CastName second) => WordsIn(first).Intersect(WordsIn(second)).Any();

    /// <summary>The words that <see cref="Separate"/> can take from the character; empty when it has only one.</summary>
    public static IReadOnlyList<string> SeparableWords(IReadOnlyList<BookCast> casts, CastName character)
    {
        string[] words = [.. EntriesOf(casts, character).Values.SelectMany(e => e.Keys).Distinct()];
        return words.Length < 2 ? [] : [.. words.Where(w => !Names.AreSame(w, character.Name))];
    }

    /// <summary>The same books, with two characters of the joined list as one. The most used one gives the name.</summary>
    internal static IReadOnlyList<BookCast> Merge(IReadOnlyList<BookCast> casts, CastName first, CastName second)
    {
        (CastName main, CastName other) = first.Count >= second.Count ? (first, second) : (second, first);
        IReadOnlyDictionary<int, CastName> mains = EntriesOf(casts, main);
        IReadOnlyDictionary<int, CastName> others = EntriesOf(casts, other);

        return [.. casts.Select((cast, i) => others.TryGetValue(i, out CastName? entry) ? MergeIn(cast, mains.GetValueOrDefault(i), entry) : cast)];

        // An entry with the name of the main character belongs to it in all books.
        BookCast MergeIn(BookCast cast, CastName? known, CastName entry)
        {
            string[] keys = entry.Name.Contains(' ', StringComparison.Ordinal) ? [.. entry.Keys, entry.Name] : [.. entry.Keys];

            CastName merged = known is null
                ? entry with { Name = main.Name, Keys = [.. keys.Distinct()] }
                : new CastName(
                    known.Name,
                    [.. known.Keys.Union(keys)],
                    [.. known.Titles.Union(entry.Titles)],
                    known.IsAnimal && entry.IsAnimal,
                    known.Count + entry.Count);

            return With(cast, [known, entry], [merged]);
        }
    }

    /// <summary>The same books, in which the word is a character of its own.</summary>
    /// <param name="casts">The books.</param>
    /// <param name="character">The character that has the word now.</param>
    /// <param name="word">One of <see cref="SeparableWords"/>.</param>
    /// <param name="counts">How often each book uses the word.</param>
    internal static IReadOnlyList<BookCast> Separate(IReadOnlyList<BookCast> casts, CastName character, string word, IReadOnlyList<int> counts)
    {
        IReadOnlyDictionary<int, CastName> entries = EntriesOf(casts, character);
        return [.. casts.Select((cast, i) => entries.TryGetValue(i, out CastName? entry) ? SeparateIn(cast, entry, counts[i]) : cast)];

        BookCast SeparateIn(BookCast cast, CastName entry, int count)
        {
            if (!entry.Keys.Contains(word))
            {
                return cast;
            }

            var separated = new CastName(word, [word], [], entry.IsAnimal, count);
            CastName rest = entry with { Keys = [.. entry.Keys.Where(k => k != word)], Count = Math.Max(0, entry.Count - count) };
            return With(cast, [entry], rest.Keys.Count == 0 ? [separated] : [rest, separated]);
        }
    }

    private static BookCast With(BookCast cast, IReadOnlyList<CastName?> without, IReadOnlyList<CastName> more) =>
        cast with { Characters = [.. cast.Characters.Where(c => !without.Contains(c)).Concat(more).OrderByDescending(c => c.Count)] };

    private static IEnumerable<string> WordsIn(CastName name) => name.Keys.Append(name.Name).SelectMany(k => Names.Key(k).Split(' '));

    /// <summary>Empty when the list is from other books.</summary>
    private static IReadOnlyDictionary<int, CastName> EntriesOf(IReadOnlyList<BookCast> casts, CastName character)
    {
        CastGroup? group = GroupsOf(casts).Find(g => IsSame(g.Join()));
        return group is null ? new Dictionary<int, CastName>() : group.Entries;

        bool IsSame(CastName joined) => joined.Name == character.Name && joined.Keys.SequenceEqual(character.Keys);
    }

    private static List<CastGroup> GroupsOf(IReadOnlyList<BookCast> casts)
    {
        var groups = new List<CastGroup>();
        for (int book = 0; book < casts.Count; book++)
        {
            // The same name says more than a shared word, which can also fit another character of the book.
            int position = book;
            var free = new List<CastGroup>(groups);
            CastName[] left = [.. casts[book].Characters.Where(n => !TryAdd(free, position, n, g => g.HasName(n.Name)))];
            foreach (CastName name in left.Where(n => !TryAdd(free, position, n, g => g.Fits(n))))
            {
                var added = new CastGroup();
                added.Add(book, name);
                groups.Add(added);
            }
        }

        return groups;
    }

    private static bool TryAdd(List<CastGroup> free, int book, CastName name, Predicate<CastGroup> fits)
    {
        if (free.Find(fits) is not { } group)
        {
            return false;
        }

        free.Remove(group);
        group.Add(book, name);
        return true;
    }
}
