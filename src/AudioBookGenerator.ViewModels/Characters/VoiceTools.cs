using AudioBookGenerator.Core.Voices;
using AudioBookGenerator.Data;
using AudioBookGenerator.Platform;

namespace AudioBookGenerator.ViewModels.Characters;

/// <summary>What a character needs to make, import, keep and play its voice samples.</summary>
internal sealed record VoiceTools(
    string Project,
    VoiceMaker Maker,
    SpeechHost Host,
    IAudioStore Audio,
    IRecordingReader Recordings,
    ISoundPlayer Player,
    SettingsViewModel Settings);
