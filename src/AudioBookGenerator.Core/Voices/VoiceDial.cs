using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Voices;

/// <summary>A number of <see cref="VoiceSettings"/> that the user can change, with its limits.</summary>
public sealed record VoiceDial(string Label, string Meaning, VoiceUnit Unit, int Minimum, int Maximum, int Step)
{
    public required Func<VoiceSettings, int> Get { get; init; }

    public required Func<VoiceSettings, int, VoiceSettings> Set { get; init; }
}
