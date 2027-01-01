using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Characters;

/// <summary>Tells people from animals and other creatures.</summary>
public static class Species
{
    private const string Human = "Human";

    /// <summary>The kind of creature. Empty for a person, and for a profile that does not say it.</summary>
    public static string OfCreature(Character character)
    {
        string species = character.Get(CharacterField.Species).Trim();
        return species.Equals(Human, StringComparison.OrdinalIgnoreCase) ? "" : species;
    }
}
