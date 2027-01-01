using AudioBookGenerator.Core.Characters;
using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Audiobooks;

/// <summary>Who tells each chapter. The choice is in the profile of the character, so it follows a new name and a deleted persona.</summary>
public static class Narrators
{
    public static Narrator Of(ChapterRef chapter, IEnumerable<Character> characters)
    {
        foreach (Character character in characters)
        {
            if (character.Narrations.FirstOrDefault(n => n.Chapter == chapter) is { } narration)
            {
                string? persona = Personas.Find(character, narration.Persona)?.Name ?? Personas.OnlyOneIn(character, chapter);
                return new Narrator(character.Name, persona);
            }
        }

        return Narrator.Standard;
    }

    /// <summary>A chapter has one narrator, so the others lose it. Without a character, the standard narrator tells the chapters.</summary>
    /// <returns>Only the characters that change.</returns>
    public static IReadOnlyList<Character> Set(
        IEnumerable<Character> characters, IReadOnlyCollection<ChapterRef> chapters, string? characterId, string? persona)
    {
        var changed = new List<Character>();
        foreach (Character character in characters)
        {
            IEnumerable<Narration> others = character.Narrations.Where(n => !chapters.Contains(n.Chapter));
            IEnumerable<Narration> added = character.Id == characterId ? chapters.Select(c => new Narration(c, persona)) : [];
            Narration[] narrations = [.. others, .. added];
            if (!narrations.SequenceEqual(character.Narrations))
            {
                changed.Add(character with { Narrations = narrations });
            }
        }

        return changed;
    }

    /// <summary>The script with this narrator in place of the standard one. So another narrator needs no new answer of the text model.</summary>
    internal static ChapterScript Apply(ChapterScript script, Narrator narrator) => script with
    {
        Lines =
        [
            .. script.Lines.Select(l => l.Speaker == Roles.Narrator ? l with { Speaker = narrator.Speaker, Persona = narrator.Persona } : l),
        ],
    };
}
