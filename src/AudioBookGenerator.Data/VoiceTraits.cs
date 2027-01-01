namespace AudioBookGenerator.Data;

/// <summary>The parts of a voice. The app writes the description for the speech model from them.</summary>
public sealed record VoiceTraits
{
    public VoiceKind Kind { get; init; }

    public VoiceGender Gender { get; init; }

    /// <summary>The age that the voice seems to have; null when it has none.</summary>
    public int? Age { get; init; }

    /// <summary>From 0 to 4. A quality that is not here is in the middle.</summary>
    public IReadOnlyDictionary<VoiceQuality, int> Levels { get; init; } = new Dictionary<VoiceQuality, int>();

    public string Accent { get; init; } = "";

    public string Mood { get; init; } = "";

    /// <summary>What the other parts cannot say, such as a lisp.</summary>
    public string Details { get; init; } = "";
}
