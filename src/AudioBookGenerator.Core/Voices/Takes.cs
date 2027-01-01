using AudioBookGenerator.Core.Audiobooks;
using AudioBookGenerator.Core.Characters;
using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Voices;

/// <summary>The rules for the voice samples of one character. Each persona has its own list, with one sample that is used.</summary>
public static class Takes
{
    /// <summary>The start of a text that speech therapists use, because it has a wide range of English sounds.</summary>
    public const string RainbowPassage = "When the sunlight strikes raindrops in the air, they act as a prism and form a rainbow. "
        + "The rainbow is a division of white light into many beautiful colors.";

    private const int LongestSample = 300;

    private const string Narration = "The old road ran north through the valley, past the grey stone bridge and the quiet church. "
        + "By evening a cold wind had risen, as usual, and the travellers pulled their cloaks close. Nobody raised a voice. "
        + "Far above them, a large shadow turned slowly in the fading light.";

    public static IReadOnlyList<VoiceTake> Of(Character character, string? persona) => [.. character.Voices.Where(v => v.Persona == persona)];

    public static VoiceTake? Used(Character character, string? persona) => Of(character, persona).FirstOrDefault(v => v.IsUsed);

    /// <summary>The samples of the other personas, and then of the other characters by name.</summary>
    public static IReadOnlyList<(Character Owner, VoiceTake Take)> Others(Character character, string? persona, IEnumerable<Character> characters)
    {
        IEnumerable<Character> others = characters.Where(c => c.Id != character.Id).OrderBy(c => c.Name, StringComparer.CurrentCultureIgnoreCase);
        return
        [
            .. character.Voices.Where(v => v.Persona != persona).Select(v => (character, v)),
            .. others.SelectMany(c => c.Voices.Select(v => (c, v))),
        ];
    }

    /// <summary>
    /// The persona whose voice speaks: the persona itself when it has a sample or its own description of the voice, else null for
    /// the shared voice.
    /// </summary>
    public static string? VoiceOwner(Character character, string? persona)
    {
        bool isOwn = Of(character, persona).Count > 0
            || Personas.Find(character, persona)?.Fields.ContainsKey(CharacterField.VoiceDescription) == true;

        return isOwn ? persona : null;
    }

    /// <summary>The recording that the user hears.</summary>
    public static string SoundOf(VoiceTake take) => take.HasPreview ? take.Id + "-preview" : take.Id;

    /// <summary>The new sample is used at once.</summary>
    public static Character Add(Character character, VoiceTake take) =>
        Use(character with { Voices = [.. character.Voices, take] }, take.Id);

    public static Character Use(Character character, string takeId)
    {
        string? persona = character.Voices.FirstOrDefault(v => v.Id == takeId)?.Persona;
        return character with { Voices = [.. character.Voices.Select(v => v.Persona == persona ? v with { IsUsed = v.Id == takeId } : v)] };
    }

    /// <summary>After the used sample goes, the newest one that is left is used.</summary>
    public static Character Remove(Character character, string takeId)
    {
        VoiceTake? removed = character.Voices.FirstOrDefault(v => v.Id == takeId);
        Character rest = character with { Voices = [.. character.Voices.Where(v => v.Id != takeId)] };
        return removed is { IsUsed: true } && Of(rest, removed.Persona) is { Count: > 0 } left ? Use(rest, left[^1].Id) : rest;
    }

    /// <summary>The description of the persona, or one from what the profile has when nobody wrote it.</summary>
    public static string DescriptionOf(Character character, string? persona)
    {
        Character view = Personas.View(character, persona);
        if (view.Get(CharacterField.VoiceDescription) is { Length: > 0 } written)
        {
            return written.Length > ProfileFields.LongestVoiceDescription ? written[..ProfileFields.LongestVoiceDescription] : written;
        }

        string[] parts = [Species.OfCreature(view), view.Get(CharacterField.Gender), view.Get(CharacterField.Age)];
        string known = string.Join(", ", parts.Where(p => p.Length > 0));
        return known.Length == 0 ? "A clear and natural adult voice." : $"A clear and natural voice: {known}.";
    }

    /// <summary>
    /// About 10 seconds: enough sound to speak a book from, and short enough to compare samples. The lines of the book can take
    /// over the mood of the sample, so the narrator has a calm one.
    /// </summary>
    public static string SampleText(string name)
    {
        if (name == Roles.Narrator)
        {
            return Narration;
        }

        string text = $"They call me {name}. I have come a long way to stand here, and I do not mean to turn back now. "
            + "So tell me, what is it that you want? Speak up, I am listening.";

        return text.Length > LongestSample ? text[..LongestSample] : text;
    }
}
