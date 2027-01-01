using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Voices;

/// <summary>A quality of a voice, on a scale with 5 levels.</summary>
/// <param name="Quality">The quality.</param>
/// <param name="Low">The name of the lowest level, for the user.</param>
/// <param name="High">The name of the highest level, for the user.</param>
/// <param name="Words">For each level. The one in the middle is not in the description: the speech model then chooses.</param>
public sealed record VoiceFacet(VoiceQuality Quality, string Low, string High, IReadOnlyList<string> Words)
{
    public const int Middle = 2;

    public const int Highest = 4;

    private const string Medium = "medium";

    /// <summary>What the voice is.</summary>
    public static IReadOnlyList<VoiceFacet> Sound { get; } =
    [
        new(VoiceQuality.Pitch, "Low", "High", ["very low-pitched", "low-pitched", Medium, "high-pitched", "very high-pitched"]),
        new(VoiceQuality.Brightness, "Dark", "Bright", ["very dark", "warm", Medium, "bright", "very bright and crisp"]),
        new(VoiceQuality.Roughness, "Smooth", "Rough", ["very smooth", "smooth", Medium, "slightly raspy", "very raspy and gravelly"]),
        new(VoiceQuality.Breath, "Clear", "Breathy", ["very clear", "clear", Medium, "slightly breathy", "very breathy"]),
        new(VoiceQuality.Nasality, "Chest", "Nasal", ["very chesty", "chesty", Medium, "slightly nasal", "very nasal"]),
    ];

    /// <summary>How the voice speaks.</summary>
    public static IReadOnlyList<VoiceFacet> Delivery { get; } =
    [
        new(VoiceQuality.Speed, "Slow", "Fast", ["very slowly", "slowly", Medium, "fast", "very fast"]),
        new(VoiceQuality.Volume, "Whisper", "Powerful", ["in a whisper", "softly", Medium, "loudly", "very loudly and powerfully"]),
        new(VoiceQuality.Energy, "Calm", "Energetic", ["very calmly", "calmly", Medium, "with energy", "with very high energy"]),
        new(VoiceQuality.Expression, "Flat", "Dramatic",
            ["in a monotone", "with little emotion", Medium, "expressively", "very dramatically"]),
    ];

    public static IReadOnlyList<VoiceFacet> All { get; } = [.. Sound, .. Delivery];

    /// <summary>A file that somebody changed can have a level that does not exist.</summary>
    public int LevelIn(VoiceTraits traits) => Math.Clamp(traits.Levels.GetValueOrDefault(Quality, Middle), 0, Highest);
}
