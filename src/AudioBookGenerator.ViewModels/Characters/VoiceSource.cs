namespace AudioBookGenerator.ViewModels.Characters;

/// <summary>Where the next sample comes from. It changes only the page, and no sample.</summary>
public enum VoiceSource
{
    Text,
    Guide,
    File,
    OtherVoice,
}
