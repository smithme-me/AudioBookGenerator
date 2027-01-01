namespace AudioBookGenerator.Data;

/// <summary>
/// A sample of a voice that the user can hear and pick. The persona is null for the voice of the shared profile. The recording
/// is beside the profile, in <see cref="IAudioStore"/>.
/// </summary>
public sealed record VoiceTake(string Id, string? Persona, string Description, string Text, bool IsUsed)
{
    /// <summary>The number that gives this voice again. A file from an older version does not have it.</summary>
    public int? Seed { get; init; }

    /// <summary>Null for the standard ones, and in a file from an older version.</summary>
    public VoiceSettings? Settings { get; init; }

    /// <summary>True when a second recording has the sound with the settings. The first one stays the pattern of the voice.</summary>
    public bool HasPreview { get; init; }
}
