using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Characters;

public static class CharacterFilter
{
    /// <summary>Searches the names, the personas and the role. An empty text matches every character.</summary>
    public static bool Matches(Character character, string text)
    {
        string term = text.Trim();
        return character.Aliases.Append(character.Name).Append(character.Get(CharacterField.Role)).Concat(character.Personas.Select(p => p.Name))
            .Any(t => t.Contains(term, StringComparison.OrdinalIgnoreCase));
    }
}
