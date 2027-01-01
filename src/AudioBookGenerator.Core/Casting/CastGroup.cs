using AudioBookGenerator.Core.Characters;
using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Casting;

/// <summary>One character of a series, with its entry in each book. A book has at most one entry for it.</summary>
internal sealed class CastGroup
{
    private readonly SortedDictionary<int, CastName> _entries = [];

    /// <summary>The entries by the position of their book.</summary>
    public IReadOnlyDictionary<int, CastName> Entries => _entries;

    public void Add(int book, CastName entry) => _entries.Add(book, entry);

    public bool HasName(string name) => _entries.Values.Any(e => Names.AreSame(e.Name, name));

    public bool Fits(CastName name) => _entries.Values.Any(e => Names.AreSameCharacter(e.Name, e.Keys, name.Name, name.Keys));

    /// <summary>The name comes from the book that uses the character most. The other names are keys, so that each book finds its own.</summary>
    public CastName Join()
    {
        CastName[] entries = [.. _entries.Values];
        string name = entries.MaxBy(e => e.Count)?.Name ?? "";
        string[] keys = [.. entries.SelectMany(e => e.Keys).Distinct()];
        string[] names = [.. entries.Select(e => e.Name).Where(n => n != name).Except(keys)];
        return new CastName(
            name,
            [.. keys, .. names],
            [.. entries.SelectMany(e => e.Titles).Distinct()],
            entries.All(e => e.IsAnimal),
            entries.Sum(e => e.Count));
    }
}
