using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Characters;

/// <summary>The rules for the personas of one character. Each method gives the character with the change.</summary>
public static class Personas
{
    /// <summary>The profile as it is for the persona: its own fields over the fields of the character.</summary>
    public static Character View(Character character, string? persona)
    {
        if (Find(character, persona) is not { } found)
        {
            return character;
        }

        var fields = new Dictionary<CharacterField, string>(character.Fields);
        foreach ((CharacterField field, string text) in found.Fields)
        {
            fields[field] = text;
        }

        return character with { Fields = fields, Voice = found.Voice ?? character.Voice };
    }

    public static Persona? Find(Character character, string? persona) => character.Personas.FirstOrDefault(p => p.Name == persona);

    /// <summary>Null when the character has no persona in the chapter, or more than one.</summary>
    public static string? OnlyOneIn(Character character, ChapterRef chapter)
    {
        Persona[] personas = [.. character.Personas.Where(p => p.Chapters.Contains(chapter))];
        return personas.Length == 1 ? personas[0].Name : null;
    }

    /// <summary>An empty name, or one that the character has, changes nothing.</summary>
    public static Character Add(Character character, string persona)
    {
        var added = new Persona(persona, new Dictionary<CharacterField, string>(), []);
        return IsFree(character, persona) ? character with { Personas = [.. character.Personas, added] } : character;
    }

    public static Character Remove(Character character, string persona) =>
        character with
        {
            Personas = [.. character.Personas.Where(p => p.Name != persona)],
            Voices = [.. character.Voices.Where(v => v.Persona != persona)],
            Narrations = MoveNarrations(character, persona, name: null),
        };

    /// <summary>An empty name, or one that the character has, changes nothing.</summary>
    public static Character Rename(Character character, string persona, string name)
    {
        if (!IsFree(character, name))
        {
            return character;
        }

        return Change(character, persona, p => p with { Name = name }) with
        {
            Voices = [.. character.Voices.Select(v => v.Persona == persona ? v with { Persona = name } : v)],
            Narrations = MoveNarrations(character, persona, name),
        };
    }

    /// <summary>An empty text takes the field away from the persona, so that the text of the character shows again.</summary>
    public static Character SetField(Character character, string? persona, CharacterField field, string text)
    {
        if (persona is null)
        {
            return character with { Fields = With(character.Fields, field, text) };
        }

        return Change(character, persona, p => p with { Fields = With(p.Fields, field, text) });
    }

    public static Character SetVoice(Character character, string? persona, VoiceTraits voice) =>
        persona is null ? character with { Voice = voice } : Change(character, persona, p => p with { Voice = voice });

    /// <summary>Puts the persona in the chapter, or takes it out. Another persona can stay there.</summary>
    public static Character Toggle(Character character, string persona, ChapterRef chapter) => Change(character, persona, p => p with
    {
        Chapters = p.Chapters.Contains(chapter) ? [.. p.Chapters.Where(c => c != chapter)] : [.. p.Chapters, chapter],
    });

    private static Narration[] MoveNarrations(Character character, string persona, string? name) =>
        [.. character.Narrations.Select(n => n.Persona == persona ? n with { Persona = name } : n)];

    private static bool IsFree(Character character, string name) =>
        name.Length > 0 && !character.Personas.Any(p => p.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

    private static Character Change(Character character, string persona, Func<Persona, Persona> change) =>
        character with { Personas = [.. character.Personas.Select(p => p.Name == persona ? change(p) : p)] };

    private static Dictionary<CharacterField, string> With(IReadOnlyDictionary<CharacterField, string> fields, CharacterField field, string text)
    {
        var changed = new Dictionary<CharacterField, string>(fields);
        if (string.IsNullOrWhiteSpace(text))
        {
            changed.Remove(field);
        }
        else
        {
            changed[field] = text;
        }

        return changed;
    }
}
