using AudioBookGenerator.Core.Characters;
using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Casting;

/// <summary>Joins the words that mean one character.</summary>
internal static class CastBuilder
{
    private const int ShortestPart = 3;
    private const int FewestWithTitle = 3;

    /// <summary>The most used first, and names that look like each other together, so that the model sees both.</summary>
    public static IReadOnlyList<NameUse> InOrder(IReadOnlyList<NameUse> uses)
    {
        var ordered = new List<NameUse>();
        var left = new List<NameUse>(uses);
        while (left.Count > 0)
        {
            NameUse first = left[0];
            ordered.AddRange(left.Where(u => u == first || AreAlike(first.Word, u.Word)));
            left.RemoveAll(u => u == first || AreAlike(first.Word, u.Word));
        }

        return ordered;
    }

    /// <summary>The pairs that can be one character: "Kell" and "Kellan", or "Greg" and "Miller" with two forms of one full name.</summary>
    public static IReadOnlyList<(NameUse First, NameUse Second)> Alike(IReadOnlyList<NameUse> uses, IReadOnlyList<NameMeaning> meanings)
    {
        ILookup<string, string> full = Characters(meanings).ToLookup(m => m.Word, m => m.FullName, StringComparer.Ordinal);
        NameUse[] people = [.. uses.Where(u => full.Contains(u.Word))];

        IEnumerable<(NameUse First, NameUse Second)> alike = people.SelectMany((first, i) =>
            people.Skip(i + 1).Where(second => AreAlike(first.Word, second.Word) || HaveOneFullName(first.Word, second.Word, full))
                .Select(second => (first, second)));

        return [.. alike.Where(p => !full[p.First.Word].Intersect(full[p.Second.Word], StringComparer.OrdinalIgnoreCase).Any())];
    }

    public static IReadOnlyList<CastName> Build(
        IReadOnlyList<NameUse> uses, IReadOnlyList<NameMeaning> meanings, IReadOnlyList<(string First, string Second)> same)
    {
        NameMeaning[] people = [.. Characters(meanings)];
        ILookup<string, NameMeaning> byWord = people.ToLookup(m => m.Word, StringComparer.Ordinal);
        List<List<NameMeaning>> groups = [.. people.GroupBy(m => m.FullName, StringComparer.OrdinalIgnoreCase).Select(g => g.ToList())];
        foreach ((string first, string second) in same)
        {
            List<NameMeaning>? target = groups.Find(g => g.Exists(m => m.Word == first));
            List<NameMeaning>? other = groups.Find(g => g != target && g.Exists(m => m.Word == second));
            if (target is not null && other is not null)
            {
                target.AddRange(other);
                groups.Remove(other);
            }
        }

        var useOf = uses.ToDictionary(u => u.Word, StringComparer.Ordinal);
        return [.. groups.Select(g => Create(g, byWord, useOf, meanings)).Concat(OfFamilies(uses, meanings)).OrderByDescending(c => c.Count)];
    }

    /// <summary>"Father Miller", when the model says only that Miller is a family.</summary>
    private static IEnumerable<CastName> OfFamilies(IReadOnlyList<NameUse> uses, IReadOnlyList<NameMeaning> meanings)
    {
        HashSet<string> titles = [.. meanings.Where(m => m.Kind == NameKind.Title).Select(m => m.Word)];
        HashSet<string> others = [.. meanings.Where(m => m.Kind == NameKind.Other).Select(m => m.Word)];
        others.ExceptWith(Characters(meanings).Select(m => m.Word));
        return
        [
            .. uses.Where(u => others.Contains(u.Word)).SelectMany(u => u.Before.Where(b => titles.Contains(b.Key) && b.Value >= FewestWithTitle)
                .Select(b => new CastName($"{b.Key} {u.Word}", [$"{b.Key} {u.Word}"], [b.Key], IsAnimal: false, b.Value))),
        ];
    }

    private static IEnumerable<NameMeaning> Characters(IReadOnlyList<NameMeaning> meanings) =>
        meanings.Where(m => m.Kind is NameKind.Person or NameKind.Animal);

    private static CastName Create(
        List<NameMeaning> group, ILookup<string, NameMeaning> byWord, Dictionary<string, NameUse> useOf, IReadOnlyList<NameMeaning> meanings)
    {
        NameMeaning main = group.MaxBy(m => useOf[m.Word].Count) ?? group[0];

        // A word that means two characters is a key of neither: only the full name tells who is meant.
        string[] keys = [.. group.Select(m => byWord[m.Word].Skip(1).Any() ? m.FullName : m.Word).Distinct()];
        HashSet<string> before = [.. group.SelectMany(m => useOf[m.Word].Before.Keys)];
        NameMeaning[] titles = [.. meanings.Where(m => m.Kind == NameKind.Title)];
        HashSet<string> held = [.. titles.Where(t => before.Contains(t.Word)).Select(t => t.FullName.ToUpperInvariant())];
        string[] words = [.. titles.Where(t => held.Contains(t.FullName.ToUpperInvariant())).Select(t => t.Word).Distinct()];

        bool isAnimal = group.TrueForAll(m => m.Kind == NameKind.Animal);
        return new CastName(main.FullName, keys, words, isAnimal, group.Select(m => m.Word).Distinct().Sum(w => useOf[w].Count));
    }

    /// <summary>The model sees the words of one name in different questions, and can answer with "Greg Miller" and "Greg Alan Miller".</summary>
    private static bool HaveOneFullName(string first, string second, ILookup<string, string> full)
    {
        // A word that means two characters cannot say which of them to join.
        if (full[first].ToArray() is not [{ } firstFull] || full[second].ToArray() is not [{ } secondFull])
        {
            return false;
        }

        string[] firstWords = Names.Key(firstFull).Split(' ');
        string[] secondWords = Names.Key(secondFull).Split(' ');

        return Names.AreFormsOfOneName(firstFull, secondFull)
            || IsFamilyNameOf(second, secondWords, firstWords, full)
            || IsFamilyNameOf(first, firstWords, secondWords, full);
    }

    /// <summary>
    /// "Miller" as "Gregory Miller", when "Greg Miller" is there and no word means Gregory. With a Gregory in the book, the two
    /// are members of one family.
    /// </summary>
    private static bool IsFamilyNameOf(string word, string[] ownWords, string[] otherWords, ILookup<string, string> full)
    {
        string key = Names.Key(word);
        if (ownWords[0] == key || otherWords.Length == 1)
        {
            return false;
        }

        return otherWords.Contains(key) && full.All(f => Names.Key(f.Key) != ownWords[0]);
    }

    private static bool AreAlike(string first, string second)
    {
        string shorter = first.Length <= second.Length ? first : second;
        string longer = first.Length <= second.Length ? second : first;
        return shorter.Length >= ShortestPart && !Names.AreSame(first, second) && longer.Contains(shorter, StringComparison.OrdinalIgnoreCase);
    }
}
