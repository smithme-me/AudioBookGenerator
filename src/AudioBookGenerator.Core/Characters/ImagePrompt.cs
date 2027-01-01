using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Characters;

/// <summary>The looks of a character as one line for an image model, such as in ComfyUI. </summary>
public static class ImagePrompt
{
    private static readonly (CharacterField Field, string Prefix)[] s_parts =
    [
        (CharacterField.Gender, ""), (CharacterField.Age, "age "), (CharacterField.Build, ""), (CharacterField.Face, "face: "),
        (CharacterField.Hair, "hair: "), (CharacterField.Eyes, "eyes: "), (CharacterField.Skin, "skin: "),
        (CharacterField.Marks, "marks: "), (CharacterField.Clothing, "wears "),
    ];

    /// <summary>The user's own prompt, or else the one from the profile. A persona does not get the own prompt of the shared profile.</summary>
    public static string Of(Character character, string? persona)
    {
        string own = Own(character, persona);
        return own.Length > 0 ? own : From(Personas.View(character, persona));
    }

    /// <summary>What the user wrote in place of the made prompt; empty when the prompt follows the profile.</summary>
    public static string Own(Character character, string? persona)
    {
        if (persona is null)
        {
            return character.Get(CharacterField.ImagePrompt);
        }

        return Personas.Find(character, persona)?.Fields.GetValueOrDefault(CharacterField.ImagePrompt) ?? "";
    }

    /// <summary>Takes the prompt from the user. An empty text, or the text of the profile, lets the prompt follow the profile again.</summary>
    public static Character SetOwn(Character character, string? persona, string text)
    {
        string own = text.Trim();
        bool isMade = own == From(Personas.View(character, persona));
        return Personas.SetField(character, persona, CharacterField.ImagePrompt, isMade ? "" : own);
    }

    /// <summary>Empty when the profile says nothing about the looks.</summary>
    public static string From(Character character)
    {
        var parts = new List<string>();
        foreach ((CharacterField field, string prefix) in s_parts)
        {
            string text = OneLine(character.Get(field));
            if (text.Length > 0)
            {
                parts.Add(prefix + text);
            }
        }

        // An image model draws a person unless the first words say something else.
        string species = Species.OfCreature(character);
        string subject = species.Length == 0 ? "character portrait" : $"portrait of a creature, not human: {OneLine(species)}";
        return parts.Count == 0 && species.Length == 0 ? "" : string.Join(", ", parts.Prepend(subject));
    }

    private static string OneLine(string text) => text.ReplaceLineEndings(" ").Trim().TrimEnd('.', ',', ';');
}
