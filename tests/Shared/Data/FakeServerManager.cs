using AudioBookGenerator.Data;

namespace AudioBookGenerator.Tests;

/// <summary>A list with one server for each speech model. One runs at a time.</summary>
internal sealed class FakeServerManager(FakeSpeechModel speech) : IServerManager
{
    public const string Design = "Voices";
    public const string Clone = "Lines";
    public const string DesignModel = "Qwen/Qwen3-TTS-12Hz-1.7B-VoiceDesign";
    public const string CloneModel = "Qwen/Qwen3-TTS-12Hz-1.7B-Base";

    /// <summary>What it did, such as <c>start Voices</c>. A look at the list is not here.</summary>
    public List<string> Commands { get; } = [];

    public List<ListedServer> Servers { get; } =
    [
        new(Design, "http://127.0.0.1:8880", DesignModel, IsRunning: false),
        new(Clone, "http://127.0.0.1:8881", CloneModel, IsRunning: false),
    ];

    /// <summary>How often the app asked for the list.</summary>
    public int Looks { get; private set; }

    /// <summary>Thrown by the next start.</summary>
    public DataException? StartError { get; set; }

    /// <summary>Thrown by the list, the icon and the window.</summary>
    public DataException? Error { get; set; }

    /// <summary>A start waits for this, so that a test decides when it ends.</summary>
    public Task StartGate { get; set; } = Task.CompletedTask;

    /// <summary>A stop waits for this.</summary>
    public Task StopGate { get; set; } = Task.CompletedTask;

    /// <summary>The user already has the app open.</summary>
    public bool HasIcon { get; set; }

    /// <summary>As when the user starts it.</summary>
    public void Run(string name) => Set(name, isRunning: true);

    public Task<IReadOnlyList<ListedServer>> GetServersAsync(CancellationToken cancellationToken)
    {
        Looks++;
        return Error is null ? Task.FromResult<IReadOnlyList<ListedServer>>([.. Servers]) : throw Error;
    }

    public async Task<ServerStart> StartAsync(string name, CancellationToken cancellationToken)
    {
        Commands.Add($"start {name}");
        await StartGate;
        if (StartError is not null)
        {
            throw StartError;
        }

        ListedServer server = Servers.Single(s => s.Name == name);
        string[] others = [.. Servers.Where(s => s.IsRunning && s.Name != name).Select(s => s.Name)];
        foreach (string other in others)
        {
            Set(other, isRunning: false);
        }

        Set(name, isRunning: true);
        return new ServerStart(new SpeechEndpoint(server.Address, server.Model ?? ""), !server.IsRunning, others);
    }

    public async Task StopAsync(string name, CancellationToken cancellationToken)
    {
        Commands.Add($"stop {name}");
        await StopGate;
        Set(name, isRunning: false);
    }

    public Task<bool> ShowIconAsync(CancellationToken cancellationToken)
    {
        if (Error is not null)
        {
            throw Error;
        }

        bool isNew = !HasIcon;
        HasIcon = true;
        return Task.FromResult(isNew);
    }

    public Task HideIconAsync(CancellationToken cancellationToken)
    {
        HasIcon = false;
        return Task.CompletedTask;
    }

    public Task OpenAsync(CancellationToken cancellationToken)
    {
        Commands.Add("open");
        return Error is null ? Task.CompletedTask : throw Error;
    }

    private void Set(string name, bool isRunning)
    {
        int i = Servers.FindIndex(s => s.Name == name);
        Servers[i] = Servers[i] with { IsRunning = isRunning };
        speech.Models[Servers[i].Address] = isRunning ? Servers[i].Model : null;
    }
}
