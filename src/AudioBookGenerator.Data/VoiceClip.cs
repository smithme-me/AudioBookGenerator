namespace AudioBookGenerator.Data;

/// <summary>A recording in WAV form, with the words that it says.</summary>
public sealed record VoiceClip(byte[] Audio, string Text);
