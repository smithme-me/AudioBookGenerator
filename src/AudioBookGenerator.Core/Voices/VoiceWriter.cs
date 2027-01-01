using System.Globalization;
using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Voices;

/// <summary>Writes the description of a voice for the speech model.</summary>
public static class VoiceWriter
{
    // Together with the words of all levels, the description stays below the limit of the speech server.
    public const int LongestDetails = 400;

    public const int LongestAccent = 60;

    public static IReadOnlyList<string> Moods { get; } =
    [
        "calm", "cheerful", "gentle", "playful", "confident", "proud", "serious", "stern", "cold", "mysterious", "sad", "weary", "nervous", "angry",
    ];

    /// <summary>Empty for a character without a voice, and when no part says something.</summary>
    public static string Describe(VoiceTraits traits)
    {
        if (traits.Kind == VoiceKind.None)
        {
            return "";
        }

        string[] sentences =
        [
            Who(traits),
            Sentence("The accent is ", traits.Accent.Trim().TrimEnd('.')),
            Sentence("The voice is ", Words(VoiceFacet.Sound, traits)),
            Sentence("It speaks ", Words(VoiceFacet.Delivery, traits)),
            Sentence("The mood is ", traits.Mood),
            traits.Details.Trim(),
        ];

        return string.Join(' ', sentences.Where(s => s.Length > 0));
    }

    private static string Who(VoiceTraits traits)
    {
        string gender = traits.Gender switch
        {
            VoiceGender.Female => " female",
            VoiceGender.Male => " male",
            VoiceGender.Neutral => " gender-neutral",
            _ => "",
        };

        string age = traits.Age is { } years ? $", {years.ToString(CultureInfo.InvariantCulture)} years old" : "";
        return traits.Kind switch
        {
            VoiceKind.Machine => $"An artificial{gender} voice of a machine{age}.",
            VoiceKind.Creature => $"A{gender} voice of a creature, not of a person{age}.",
            _ => gender.Length + age.Length == 0 ? "" : $"A{gender} voice{age}.",
        };
    }

    private static string Sentence(string start, string words) => words.Length == 0 ? "" : $"{start}{words}.";

    private static string Words(IReadOnlyList<VoiceFacet> facets, VoiceTraits traits)
    {
        string[] words = [.. facets.Where(f => f.LevelIn(traits) != VoiceFacet.Middle).Select(f => f.Words[f.LevelIn(traits)])];
        return words.Length < 2 ? string.Concat(words) : $"{string.Join(", ", words.SkipLast(1))} and {words[^1]}";
    }
}
