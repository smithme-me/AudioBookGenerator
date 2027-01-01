using AudioBookGenerator.Core.Settings;
using AudioBookGenerator.Core.Voices;
using AudioBookGenerator.Data;
using AudioBookGenerator.Platform;
using AudioBookGenerator.Tests;
using AudioBookGenerator.ViewModels.Interfaces;

namespace AudioBookGenerator.ViewModels.Tests;

/// <summary>The services over fakes, with the settings in a folder of their own that <see cref="Dispose"/> deletes.</summary>
internal sealed class FakeServices : IAppServices, IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "AudioBookGenerator.Tests", Guid.NewGuid().ToString("N"));

    public FakeServices()
    {
        Settings = new SettingsStore(Path.Combine(_directory, "settings.json"));
        Paths = new PlatformPaths(_directory, Path.Combine(_directory, "Logs"));
        Servers = new FakeServerManager(Speech);
        Data = new DataClients(Projects, Audio, Reader, Recordings, Model, Speech, Servers);
        Platform = new FakePlatform(Programs, Player);
        SpeechHost = new SpeechHost(Speech, Model, Servers, TimeProvider.System);
    }

    public FakeProjectStore Projects { get; } = new();

    public FakeBookReader Reader { get; } = new();

    public FakeRecordingReader Recordings { get; } = new();

    public FakeLanguageModel Model { get; } = new();

    public FakeAudioStore Audio { get; } = new();

    public FakeSpeechModel Speech { get; } = new();

    public FakeServerManager Servers { get; }

    public FakePrograms Programs { get; } = new();

    public FakePlayer Player { get; } = new();

    public SpeechHost SpeechHost { get; }

    public IPlatform Platform { get; }

    public PlatformPaths Paths { get; }

    public SettingsStore Settings { get; }

    public DataClients Data { get; }

    public byte[] ReadNarratorVoice() => FakeSpeechModel.Say("I am the narrator.");

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }
}
