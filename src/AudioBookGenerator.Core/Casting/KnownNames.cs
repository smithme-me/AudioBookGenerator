using AudioBookGenerator.Core.Characters;
using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Casting;

/// <summary>Says to whom a name belongs, from the lists of characters of the books.</summary>
/// <remarks>The model sometimes gives a person nearby as another name of a character. One such answer would join the two.</remarks>
internal sealed class KnownNames(IReadOnlyList<CastName> cast)
{
    private readonly ILookup<string, CastName> _owners = cast
        .SelectMany(c => c.Keys.Append(c.Name).Select(Names.Key).Distinct().Select(k => (Key: k, Character: c)))
        .ToLookup(o => o.Key, o => o.Character);

    private readonly HashSet<string> _titles = [.. cast.SelectMany(c => c.Titles).SelectMany(t => Names.Key(t).Split(' '))];

    /// <summary>The same sighting without the names of other characters.</summary>
    public Sighting Clean(Sighting sighting)
    {
        CastName[] owners = [.. OwnersOf(sighting.Name)];
        if (owners.Length == 0)
        {
            // A name that is in no list can be another name of one character, but not of two.
            CastName[] meant = [.. sighting.Aliases.SelectMany(OwnersOf).Distinct()];
            owners = meant.Length == 1 ? meant : [];
        }

        string[] own = [.. sighting.Aliases.Where(a => !OwnersOf(a).Any() || OwnersOf(a).Intersect(owners).Any())];
        return own.Length == sighting.Aliases.Count ? sighting : sighting with { Aliases = own };
    }

    /// <summary>"Scout Joel" belongs to Joel, also when the list has only "Joel".</summary>
    private IEnumerable<CastName> OwnersOf(string name)
    {
        string key = Names.Key(name);
        return _owners.Contains(key) ? _owners[key] : _owners[string.Join(' ', key.Split(' ').SkipWhile(_titles.Contains))];
    }
}
