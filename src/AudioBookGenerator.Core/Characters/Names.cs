using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Characters;

/// <summary>When two names mean the same character.</summary>
public static class Names
{
    public static bool AreSame(string first, string second) => string.Equals(Key(first), Key(second), StringComparison.Ordinal);

    /// <summary>
    /// A shared alias is not enough: two characters can both be "the captain". One of the two main names must be known for the other,
    /// or both must be forms of one name with a shared alias.
    /// </summary>
    public static bool AreSameCharacter(string name, IReadOnlyList<string> aliases, string otherName, IReadOnlyList<string> otherAliases)
    {
        if (AreSame(name, otherName) || IsIn(otherAliases, name) || IsIn(aliases, otherName))
        {
            return true;
        }

        return AreFormsOfOneName(name, otherName) && aliases.Any(a => IsIn(otherAliases, a));
    }

    /// <summary>The character with this name, or else the one with this alias.</summary>
    public static Character? Find(IReadOnlyList<Character> characters, string name) =>
        characters.FirstOrDefault(c => AreSame(c.Name, name)) ?? characters.FirstOrDefault(c => c.Aliases.Any(a => AreSame(a, name)));

    /// <summary>
    /// The saved character for one of a list of characters. An alias does not count when its owner is another one of the list:
    /// the profile of one would replace the profile of the other.
    /// </summary>
    public static Character? FindSaved(
        IReadOnlyList<Character> characters, string name, IReadOnlyList<string> aliases, IReadOnlyCollection<string> list) =>
        characters.FirstOrDefault(c => AreSame(c.Name, name))
        ?? characters.FirstOrDefault(c => AreSameCharacter(c.Name, c.Aliases, name, aliases) && !list.Any(n => AreSame(n, c.Name)));

    /// <summary>Both lists without repeats, and without the main name.</summary>
    public static IReadOnlyList<string> Join(string name, IEnumerable<string> aliases, IEnumerable<string> more) =>
        [.. aliases.Concat(more).Select(a => a.Trim()).Where(a => a.Length > 0 && !AreSame(a, name)).DistinctBy(Key)];

    /// <summary>"Greg Miller" and "Greg Alan Miller". A single word is no form: "Greg" can be each Greg of the book.</summary>
    internal static bool AreFormsOfOneName(string first, string second)
    {
        string[] words = [.. Key(first).Split(' ').Distinct()];
        string[] otherWords = [.. Key(second).Split(' ').Distinct()];
        int shared = words.Intersect(otherWords).Count();
        return shared > 1 && shared == Math.Min(words.Length, otherWords.Length);
    }

    /// <summary>Equal for names that are the same.</summary>
    internal static string Key(string name) =>
        string.Join(' ', name.ToUpperInvariant().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Where(w => w != "THE"));

    private static bool IsIn(IReadOnlyList<string> aliases, string name) => aliases.Any(a => AreSame(a, name));
}
