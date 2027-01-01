using System.Collections.Concurrent;
using AudioBookGenerator.Core.Audiobooks;
using AudioBookGenerator.Data;

namespace AudioBookGenerator.Tests;

/// <summary>Says each word in 0.4 seconds of the same tone.</summary>
internal sealed class FakeSpeechModel : ISpeechModel
{
    private const int Rate = 1000;

    /// <summary>The model at each address; none while no server runs there.</summary>
    public Dictionary<string, string?> Models { get; } = [];

    public ConcurrentQueue<(string Text, string Voice)> Spoken { get; } = [];

    public ConcurrentQueue<VoiceSettings> Settings { get; } = [];

    public ConcurrentQueue<(string Text, string Description)> Designed { get; } = [];

    public ConcurrentQueue<int> Seeds { get; } = [];

    /// <summary>The text of a line that the server refuses.</summary>
    public string? Refused { get; set; }

    /// <summary>A sample or a line waits for this, so that a test decides when it arrives.</summary>
    public Task Gate { get; set; } = Task.CompletedTask;

    public Task<string?> FindModelAsync(string address, string keyName, CancellationToken cancellationToken) =>
        Task.FromResult(Models.GetValueOrDefault(address));

    public List<ModelProvider> Providers { get; } =
        [new("openrouter", HasKey: true), new("vllm", HasKey: false), new("kokoro", HasKey: false)];

    /// <summary>The models of each provider.</summary>
    public IReadOnlyDictionary<string, string[]> ProviderModels { get; set; } = new Dictionary<string, string[]>();

    public List<(string Provider, string Name, string Key)> Keys { get; } = [];

    /// <summary>Thrown by the lists and by a save of a key.</summary>
    public DataException? ProviderError { get; set; }

    /// <summary>Where each sample and each line was asked for.</summary>
    public ConcurrentQueue<SpeechEndpoint> Endpoints { get; } = [];

    public Task<IReadOnlyList<ModelProvider>> GetProvidersAsync(
        IReadOnlyDictionary<string, string>? keyNames, CancellationToken cancellationToken) =>
        ProviderError is null ? Task.FromResult<IReadOnlyList<ModelProvider>>([.. Providers.Select(p => With(p, keyNames))]) : throw ProviderError;

    private ModelProvider With(ModelProvider provider, IReadOnlyDictionary<string, string>? keyNames)
    {
        string name = keyNames?.GetValueOrDefault(provider.Id) ?? "";
        return name.Length == 0 ? provider : provider with { HasKey = Keys.Any(k => (k.Provider, k.Name) == (provider.Id, name)) };
    }

    public Task SaveKeyAsync(string provider, string keyName, string key, CancellationToken cancellationToken)
    {
        Keys.Add((provider, keyName, key));
        return ProviderError is null ? Task.CompletedTask : throw ProviderError;
    }

    public Task<IReadOnlyList<string>> GetModelsAsync(string provider, string address, string keyName, CancellationToken cancellationToken)
    {
        string[] models = ProviderModels.GetValueOrDefault(provider, []);
        return ProviderError is null ? Task.FromResult<IReadOnlyList<string>>(models) : throw ProviderError;
    }

    public async Task<byte[]> DesignAsync(
        SpeechEndpoint server, string description, string text, int seed, CancellationToken cancellationToken)
    {
        Endpoints.Enqueue(server);
        Seeds.Enqueue(seed);
        Designed.Enqueue((text, description));
        await Gate.WaitAsync(cancellationToken);
        return Say(text);
    }

    public async Task<byte[]> SpeakAsync(
        SpeechEndpoint server, VoiceClip voice, VoiceSettings settings, string text, CancellationToken cancellationToken)
    {
        if (text == Refused)
        {
            throw new DataException("The server refused the line.", innerException: null);
        }

        Endpoints.Enqueue(server);
        Spoken.Enqueue((text, voice.Text));
        Settings.Enqueue(settings);
        await Gate.WaitAsync(cancellationToken);
        return Say(text);
    }

    private static int LengthOf(string text) => text.Split(' ').Length * Rate * 4 / 10;

    public static byte[] Say(string text) => new Wave(Rate, new short[LengthOf(text)].Select(_ => (short)3000).ToArray()).ToFile();
}
