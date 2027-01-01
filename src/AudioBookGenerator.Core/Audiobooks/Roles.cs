using AudioBookGenerator.Core.Analysis;
using AudioBookGenerator.Core.Characters;
using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Audiobooks;

/// <summary>
/// Who can speak in a chapter. The narrator and the two voices for people without a profile are characters too, so the user hears
/// and changes them on the same page.
/// </summary>
public static class Roles
{
    public const string Narrator = "Narrator";
    private const string OtherMan = "Other man";
    private const string OtherWoman = "Other woman";

    private static readonly Dictionary<string, string> s_voices = new(StringComparer.Ordinal)
    {
        [Narrator] = "A male voice, 45 years old. Medium-low pitch, calm and even pace, warm and clear, with full resonance. "
            + "A neutral accent. The voice of an experienced audiobook narrator, who tells a story and does not act.",
        [OtherMan] = "A male voice, 40 years old. Medium pitch, natural pace, plain and slightly rough. A neutral accent.",
        [OtherWoman] = "A female voice, 40 years old. Medium pitch, natural pace, plain and clear. A neutral accent.",
    };

    /// <summary>True for the three that are always there.</summary>
    public static bool IsStandard(Character character) => s_voices.ContainsKey(character.Name);

    /// <summary>The characters that the notes or the text put in the chapter, and then the three that are always there.</summary>
    /// <param name="chapter">The chapter.</param>
    /// <param name="text">Its text.</param>
    /// <param name="narrator">In a story with "I", the text can be without the name of the narrator, who speaks too.</param>
    /// <param name="characters">All characters of the project.</param>
    public static IReadOnlyList<Role> In(ChapterRef chapter, string text, Narrator narrator, IEnumerable<Character> characters)
    {
        string words = Quotes.Normalize(text);
        IEnumerable<Character> present = characters.Where(c => !IsStandard(c)).Where(c => c.Name == narrator.Speaker || IsIn(c, chapter, words));
        return
        [
            .. present.SelectMany(c => RolesOf(c, chapter)),
            new Role(OtherMan, OtherMan, Persona: null, "a man or a boy who is not in this list"),
            new Role(OtherWoman, OtherWoman, Persona: null, "a woman or a girl who is not in this list"),
            new Role(Narrator, Narrator, Persona: null, "not speech: a title, a sign, a letter, or a word in quotation marks"),
        ];
    }

    /// <summary>The character of the name, or a new profile for one of the three that are always there. Else the narrator speaks.</summary>
    public static Character Find(string speaker, IReadOnlyList<Character> characters)
    {
        Character? found = characters.FirstOrDefault(c => Names.AreSameCharacter(speaker, [], c.Name, c.Aliases));
        if (found is not null)
        {
            return found;
        }

        return s_voices.TryGetValue(speaker, out string? voice)
            ? Character.Named(speaker) with { Fields = new Dictionary<CharacterField, string> { [CharacterField.VoiceDescription] = voice } }
            : Find(Narrator, characters);
    }

    /// <summary>True when the notes or the text put the character in the chapter.</summary>
    internal static bool IsIn(Character character, ChapterRef chapter, string words)
    {
        bool isNoted = character.Personas.SelectMany(p => p.Chapters).Concat(character.Chapters).Contains(chapter);
        return isNoted || character.Aliases.Prepend(character.Name).Any(n => words.Contains(Quotes.Normalize(n), StringComparison.Ordinal));
    }

    private static IEnumerable<Role> RolesOf(Character character, ChapterRef chapter)
    {
        Persona[] personas = [.. character.Personas.Where(p => p.Chapters.Contains(chapter))];
        return personas.Length < 2
            ? [new Role(character.Name, character.Name, personas.FirstOrDefault()?.Name, About(character))]
            : personas.Select(p => new Role($"{character.Name} ({p.Name})", character.Name, p.Name, About(Personas.View(character, p.Name))));
    }

    private static string About(Character character)
    {
        string aliases = character.Aliases.Count == 0 ? "" : "also " + string.Join(", ", character.Aliases);

        string[] parts =
        [
            aliases, Species.OfCreature(character), character.Get(CharacterField.Gender), character.Get(CharacterField.Age),
            character.Get(CharacterField.Role),
        ];

        return string.Join("; ", parts.Where(p => p.Length > 0));
    }
}
