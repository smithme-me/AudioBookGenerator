using AudioBookGenerator.Core.Settings;
using AudioBookGenerator.Core.Voices;
using AudioBookGenerator.Data;
using AudioBookGenerator.Platform;

namespace AudioBookGenerator.ViewModels.Interfaces;

/// <summary>What the view models use from Core, Data and the platform; tests give them fakes.</summary>
public interface IAppServices
{
    IPlatform Platform { get; }

    PlatformPaths Paths { get; }

    SettingsStore Settings { get; }

    DataClients Data { get; }

    SpeechHost SpeechHost { get; }

    /// <summary>The recording of the voice that each narrator starts with, as a WAV file.</summary>
    byte[] ReadNarratorVoice();
}
