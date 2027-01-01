using AudioBookGenerator.Core.Settings;
using AudioBookGenerator.Core.Voices;
using AudioBookGenerator.Data;
using AudioBookGenerator.Platform;
using AudioBookGenerator.ViewModels.Interfaces;

namespace AudioBookGenerator.ViewModels;

/// <summary>The composition root: the one place that creates the services of the app.</summary>
public sealed class AppServices : IAppServices
{
    private static readonly SettingsStore s_settings = new(AppPaths.SettingsFile);

    private readonly Func<byte[]> _narratorVoice;

    /// <param name="platform">The OS.</param>
    /// <param name="narratorVoice">Reads the recording, which is a resource of the app.</param>
    public AppServices(IPlatform platform, Func<byte[]> narratorVoice)
    {
        _narratorVoice = narratorVoice;
        Platform = platform;
        Data = DataClients.Create(() => s_settings.Load().Library, AppPaths.SpeechDirectory, platform.Programs);
        SpeechHost = new SpeechHost(Data.Speech, Data.Model, Data.Servers, TimeProvider.System);
    }

    /// <summary>The folders for <c>PlatformProvider.Create</c>, so the App project needs no Core type.</summary>
    public static PlatformPaths DefaultPaths { get; } = new(AppPaths.DataDirectory, AppPaths.LogsDirectory);

    public IPlatform Platform { get; }

    public PlatformPaths Paths => DefaultPaths;

    public SettingsStore Settings { get; } = s_settings;

    public DataClients Data { get; }

    public SpeechHost SpeechHost { get; }

    public byte[] ReadNarratorVoice() => _narratorVoice();
}
