using AudioBookGenerator.Core.Voices;
using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Analysis;

/// <summary>The part of a question that asks for a voice. The shape forces a level for each quality, so that the chart is complete.</summary>
internal static class VoiceQuestion
{
    private const int Youngest = 5;
    private const int Oldest = 90;
    private const string Nothing = "none";

    /// <summary>For a persona with the voice of its character.</summary>
    private const string Same = "same";

    private static readonly Dictionary<string, VoiceKind> s_kinds = new(StringComparer.OrdinalIgnoreCase)
    {
        ["person"] = VoiceKind.Person,
        ["machine"] = VoiceKind.Machine,
        ["creature"] = VoiceKind.Creature,
        [Nothing] = VoiceKind.None,
    };

    private static readonly Dictionary<string, VoiceGender> s_genders = new(StringComparer.OrdinalIgnoreCase)
    {
        ["female"] = VoiceGender.Female,
        ["male"] = VoiceGender.Male,
        ["neutral"] = VoiceGender.Neutral,
        [Nothing] = VoiceGender.Any,
    };

    public static string Rules { get; } = $$"""


        Rules for the voice:
        - The voice goes to a speech model that makes a new voice from these values alone. It does not know the book. You may
          choose what the facts leave open, but a fact about the sound, such as a rasp or an accent, always comes first.
        - In speaks, say what makes the sound. A character that has no speech of its own and talks through a machine, such as a
          translator, is a "machine": its voice is clear, even and artificial, without the size and the breath of the body.
          A creature that speaks with its own mouth is a "creature", and its voice fits its body. A creature that makes only
          sounds, such as an eagle or a horse, is "none". All others are a "person".
        - The age is the age that the voice of a person seems to have, from {{Youngest}} to {{Oldest}}, also when the character has lived for
          centuries. It is 0 for a machine and a creature. Their gender is "{{Nothing}}", unless a fact gives it.
        - In qualities, give a level for every quality. The level "medium" is the voice that most people have. Give another level
          only to the 2 to 4 qualities that a stranger notices first, and make it strong. If you give a strong level to each
          quality, all characters sound the same.
        - The pitch is for that gender. Choose low only when a fact or the body asks for it, and not because the character is
          calm, serious or important.
        - Give an accent only if it fits, and use a real one, such as Scottish. The speech model knows no place from the book.
          Else the text is empty.
        - The mood is the usual one, or "{{Nothing}}".
        - In details, say in 1 short sentence what the qualities cannot say, such as a lisp, a drawl, a singsong or a huge body. Most
          voices have none; then the text is empty. Never repeat a quality there, such as a hoarse or loud voice. Leave out how the
          voice changes, such as "sharp when angry", and leave out the choice of words, swearing and what the character talks
          about. Never name a person.

        The levels of the qualities:
        """ + string.Concat(VoiceFacet.All.Select(f => $"\n- {f.Quality}: {string.Join(", ", f.Words)}"));

    public static JsonShape Shape { get; } = ShapeWith([.. s_kinds.Keys]);

    public static JsonShape ShapeOfPersona { get; } = ShapeWith([Same, .. s_kinds.Keys]);

    /// <summary>Null when a persona has the voice of its character.</summary>
    /// <exception cref="DataException">The voice is not complete. A server can ignore the shape, so this checks it again.</exception>
    public static VoiceTraits? Read(VoiceAnswer? answer)
    {
        string speaks = answer?.Speaks?.Trim() ?? "";
        if (speaks == Same)
        {
            return null;
        }

        if (answer is null || !s_kinds.TryGetValue(speaks, out VoiceKind kind))
        {
            throw Incomplete("what speaks");
        }

        if (kind == VoiceKind.None)
        {
            return new VoiceTraits { Kind = kind };
        }

        string mood = answer.Mood?.Trim() ?? "";
        return new VoiceTraits
        {
            Kind = kind,
            Gender = s_genders.GetValueOrDefault(answer.Gender?.Trim() ?? "", VoiceGender.Any),
            Age = answer.Age is >= Youngest and <= Oldest ? answer.Age : null,
            Levels = VoiceFacet.All.ToDictionary(f => f.Quality, f => LevelOf(f, answer.Qualities)),
            Accent = Text(answer.Accent, VoiceWriter.LongestAccent),
            Mood = VoiceWriter.Moods.FirstOrDefault(m => m.Equals(mood, StringComparison.OrdinalIgnoreCase)) ?? "",
            Details = Text(answer.Details, VoiceWriter.LongestDetails),
        };
    }

    private static int LevelOf(VoiceFacet facet, Dictionary<string, string>? qualities)
    {
        string said = qualities?.GetValueOrDefault(facet.Quality.ToString())?.Trim() ?? "";
        int level = facet.Words.Index().Where(w => w.Item.Equals(said, StringComparison.OrdinalIgnoreCase)).Select(w => w.Index).FirstOrDefault(-1);
        return level < 0 ? throw Incomplete($"the level of {facet.Quality}") : level;
    }

    private static string Text(string? text, int most) => Answers.IsNothing(text) ? "" : Answers.Shorten(text?.Trim() ?? "", most);

    private static DataException Incomplete(string part) =>
        new($"The model did not give {part} for the voice. Try another model.", innerException: null);

    private static JsonShape ShapeWith(IReadOnlyList<string> speakers) => JsonShape.ObjectWith(new Dictionary<string, JsonShape>
    {
        ["speaks"] = JsonShape.OneOf(speakers),
        ["gender"] = JsonShape.OneOf([.. s_genders.Keys]),
        ["age"] = JsonShape.Number,
        ["qualities"] = JsonShape.ObjectWith(VoiceFacet.All.ToDictionary(f => f.Quality.ToString(), f => JsonShape.OneOf(f.Words))),
        ["accent"] = JsonShape.Text,
        ["mood"] = JsonShape.OneOf([.. VoiceWriter.Moods, Nothing]),
        ["details"] = JsonShape.Text,
    });
}
