using AudioBookGenerator.Data.Tools;

namespace AudioBookGenerator.Data.Servers;

/// <summary>TTS Server Manager, through its command <c>TTS.ServerManager.CLI</c>.</summary>
/// <param name="command">The command.</param>
/// <param name="app">The program with the window.</param>
internal sealed class ServerManager(Tool command, Tool app) : IServerManager
{
    public const string Program = "TTS.ServerManager/TTS.ServerManager.CLI";
    public const string AppProgram = "TTS.ServerManager/TTS.ServerManager";

    public async Task<IReadOnlyList<ListedServer>> GetServersAsync(CancellationToken cancellationToken)
    {
        ServerList list = await command.RunAsync(["list", "--json"], input: "", ToolJson.Default.ServerList, cancellationToken);
        List<ListedServer> servers = [];
        foreach (ServerList.ServerEntry entry in list.Servers ?? [])
        {
            if (entry is { Name: { } name, Address: { } address })
            {
                servers.Add(new ListedServer(name, address, entry.Model, entry.State == "running"));
            }
        }

        return servers;
    }

    public async Task<ServerStart> StartAsync(string name, CancellationToken cancellationToken)
    {
        StartResult result =
            await command.RunAsync(["start", name, "--only", "--json"], input: "", ToolJson.Default.StartResult, cancellationToken);

        return result is { Address: { } address, Model: { } model }
            ? new ServerStart(new SpeechEndpoint(address, model), result.Started, result.Stopped ?? [])
            : throw new DataException($"{name} runs, but its model is not known.", innerException: null);
    }

    public Task StopAsync(string name, CancellationToken cancellationToken) =>
        command.RunAsync(["stop", name], input: "", cancellationToken);

    public async Task<bool> ShowIconAsync(CancellationToken cancellationToken) =>
        (await command.RunAsync(["tray", "start", "--json"], input: "", ToolJson.Default.TrayResult, cancellationToken)).Changed;

    public Task HideIconAsync(CancellationToken cancellationToken) => command.RunAsync(["tray", "stop"], input: "", cancellationToken);

    public Task OpenAsync(CancellationToken cancellationToken) => app.RunAsync([], input: "", cancellationToken);
}
