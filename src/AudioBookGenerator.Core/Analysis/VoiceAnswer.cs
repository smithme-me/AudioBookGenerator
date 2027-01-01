namespace AudioBookGenerator.Core.Analysis;

/// <summary>The model's answer about one voice, in the shape of <see cref="VoiceQuestion"/>.</summary>
internal sealed record VoiceAnswer(
    string? Speaks,
    string? Gender,
    int? Age,
    Dictionary<string, string>? Qualities,
    string? Accent,
    string? Mood,
    string? Details);
