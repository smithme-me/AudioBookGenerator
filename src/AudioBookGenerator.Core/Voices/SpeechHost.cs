using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Voices;

/// <summary>Finds the speech server for each job, and starts it when the user wants that. For the UI thread only.</summary>
public sealed class SpeechHost(ISpeechModel model, ILanguageModel text, IServerManager manager, TimeProvider time)
{
    /// <summary>A stop takes about 10 seconds.</summary>
    private static readonly TimeSpan s_longestLeave = TimeSpan.FromSeconds(30);

    private readonly Dictionary<SpeechKind, (SpeechServer Server, SpeechEndpoint Endpoint)> _known = [];

    /// <summary>The names of the servers that the app started, also while they start.</summary>
    private readonly HashSet<string> _started = new(StringComparer.OrdinalIgnoreCase);

    private bool _isReserved;
    private bool _hasIcon;
    private (string Name, Task<Outcome> Task)? _launch;

    /// <summary>For one job at a time: a second one would change the model under the first.</summary>
    /// <returns>Ends the reservation.</returns>
    /// <exception cref="DataException">Another job uses the server.</exception>
    public IDisposable Reserve()
    {
        if (_isReserved)
        {
            throw Problem("The speech server or the graphics card is busy with another job. Try again after it ends.");
        }

        _isReserved = true;
        return new Reservation(this);
    }

    /// <summary>For a job of the text model, which needs the host only when both use one graphics card.</summary>
    /// <exception cref="DataException">Another job uses the server.</exception>
    public IDisposable? ReserveFor(ModelServer server) => server.SharesCard ? Reserve() : null;

    /// <summary>True when the app started a server that can still use the graphics card.</summary>
    public bool IsRunning => _started.Count > 0;

    /// <summary>True when the app must end something that it started before it ends itself.</summary>
    public bool MustLeave => IsRunning || _hasIcon;

    /// <param name="servers">The choice of the user.</param>
    /// <param name="kind">The model that the job needs.</param>
    /// <param name="starting">Called when the user must wait for a start, which takes 1 to 3 minutes.</param>
    /// <param name="cancellationToken">Stops the wait, and not the server.</param>
    /// <exception cref="DataException">There is no such server, or it did not start.</exception>
    public async Task<SpeechEndpoint> EnsureAsync(
        SpeechServers servers, SpeechKind kind, Action starting, CancellationToken cancellationToken)
    {
        SpeechServer server = servers.For(kind);
        if (!server.UsesManager)
        {
            return server.Model.Length == 0 && server.CanBeManaged
                ? await ConnectAsync(server, kind, cancellationToken)
                : EndpointOf(server, kind);
        }

        // The list takes seconds, and this question does not.
        bool isKnown = _known.TryGetValue(kind, out (SpeechServer Server, SpeechEndpoint Endpoint) known) && known.Server == server;

        if (isKnown && await model.FindModelAsync(known.Endpoint.Address, keyName: "", cancellationToken) == known.Endpoint.Model)
        {
            return known.Endpoint;
        }

        ListedServer listed = Find(await manager.GetServersAsync(cancellationToken), server.Name, kind);

        SpeechEndpoint endpoint = listed is { IsRunning: true, Model: { } running }
            ? new SpeechEndpoint(listed.Address, running)
            : await StartAsync(listed.Name, servers.TextModel, starting, cancellationToken);

        _known[kind] = (server, endpoint);
        return endpoint;
    }

    /// <summary>Stops only what the app started.</summary>
    /// <exception cref="DataException">A server did not stop.</exception>
    public async Task StopAsync()
    {
        foreach (string name in _started.ToList())
        {
            await manager.StopAsync(name, CancellationToken.None);
            _started.Remove(name);
        }

        if (_hasIcon)
        {
            _hasIcon = false;
            await manager.HideIconAsync(CancellationToken.None);
        }
    }

    /// <summary>For the end of the app.</summary>
    /// <exception cref="DataException">A server did not stop; the app must end too.</exception>
    /// <exception cref="TimeoutException">It takes too long; the app must end too, and the stop continues without it.</exception>
    public Task LeaveAsync() => StopAsync().WaitAsync(s_longestLeave, time);

    /// <summary>A vLLM-Omni server has one model, so the user can leave its name out.</summary>
    private async Task<SpeechEndpoint> ConnectAsync(SpeechServer server, SpeechKind kind, CancellationToken cancellationToken)
    {
        string address = server.Address;
        string? found = await model.FindModelAsync(address, server.KeyName, cancellationToken);
        if (found is null)
        {
            throw Problem($"The speech server at {address} does not answer.");
        }

        return SpeechModels.Is(found, kind)
            ? new SpeechEndpoint(address, found) { KeyName = server.KeyName }
            : throw Problem($"The speech server at {address} has the model {found}, and this needs {SpeechModels.NameOf(kind)}.");
    }

    private static SpeechEndpoint EndpointOf(SpeechServer server, SpeechKind kind)
    {
        if (server.Model.Length == 0)
        {
            throw Problem($"There is no speech model of {server.Provider}. Choose one (settings, Speech).");
        }

        var endpoint = new SpeechEndpoint(server.Address, server.Model) { Provider = server.Provider, KeyName = server.KeyName };
        return SpeechModels.CanUse(endpoint, kind)
            ? endpoint
            : throw Problem($"{server.Model} of {server.Provider} cannot {SpeechModels.JobOf(kind)}. Choose another model (settings, Speech).");
    }

    private static ListedServer Find(IReadOnlyList<ListedServer> servers, string name, SpeechKind kind)
    {
        string model = SpeechModels.NameOf(kind);
        if (name.Length == 0)
        {
            // One that runs saves a start of 1 to 3 minutes.
            return SpeechModels.Of(servers, kind).OrderByDescending(s => s.IsRunning).FirstOrDefault()
                ?? throw Problem($"TTS.ServerManager has no server with the model {model}. Make one there (settings, Speech).");
        }

        ListedServer listed = servers.FirstOrDefault(s => s.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
            ?? throw Problem($"TTS.ServerManager has no server with the name {name}. Choose another one (settings, Speech).");

        bool isWrong = listed.Model is not null && !SpeechModels.Is(listed.Model, kind);
        return isWrong ? throw Problem($"The speech server {name} has the model {listed.Model}, and this needs {model}.") : listed;
    }

    private async Task<SpeechEndpoint> StartAsync(
        string name, string? textModel, Action starting, CancellationToken cancellationToken)
    {
        starting();
        if (_launch is not { Task.IsCompleted: false } launch || launch.Name != name)
        {
            launch = (name, LaunchAsync(name, textModel));
            _launch = launch;
        }

        Outcome outcome = await launch.Task.WaitAsync(cancellationToken);
        return outcome.Endpoint ?? throw Problem(outcome.Message);
    }

    /// <summary>Never fails: after a cancel nobody waits for it, but it still keeps the list of what the app started.</summary>
    private async Task<Outcome> LaunchAsync(string name, string? textModel)
    {
        bool isOurs = !_started.Add(name);
        await ShowIconAsync();
        try
        {
            if (textModel is not null)
            {
                await text.UnloadAsync(textModel, CancellationToken.None);
            }

            ServerStart start = await manager.StartAsync(name, CancellationToken.None);
            _started.ExceptWith(start.Stopped);
            if (!start.IsNew && !isOurs)
            {
                _started.Remove(name);
            }

            return new Outcome(start.Endpoint, Message: "");
        }
        catch (DataException ex)
        {
            _started.Remove(name);
            return new Outcome(Endpoint: null, ex.Message);
        }
    }

    /// <summary>Fails soft: the servers also work without the icon, and some desktops have no tray.</summary>
    private async Task ShowIconAsync()
    {
        try
        {
            _hasIcon |= await manager.ShowIconAsync(CancellationToken.None);
        }
        catch (DataException)
        {
            // The start of the server gives the user its own message.
        }
    }

    private static DataException Problem(string message) => new(message, innerException: null);

    private sealed record Outcome(SpeechEndpoint? Endpoint, string Message);

    private sealed class Reservation(SpeechHost host) : IDisposable
    {
        public void Dispose() => host._isReserved = false;
    }
}
