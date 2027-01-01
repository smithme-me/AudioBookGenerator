using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Voices;

/// <summary>
/// Stops the speech servers of the app before a question to a text model that needs the same graphics card. Only a real question
/// does this, because a speech server needs minutes to start again. The job holds <see cref="SpeechHost.ReserveFor"/>.
/// </summary>
public sealed class SharedCardModel(ILanguageModel inner, SpeechHost host) : ILanguageModel
{
    public async Task<string> AskAsync(ModelServer server, ModelQuestion question, CancellationToken cancellationToken)
    {
        await MakeRoomAsync(server);
        return await inner.AskAsync(server, question, cancellationToken);
    }

    public async Task<string> SendAsync(ModelServer server, string prompt, CancellationToken cancellationToken)
    {
        await MakeRoomAsync(server);
        return await inner.SendAsync(server, prompt, cancellationToken);
    }

    public Task<IReadOnlyList<string>> GetModelsAsync(string provider, string address, string keyName, CancellationToken cancellationToken) =>
        inner.GetModelsAsync(provider, address, keyName, cancellationToken);

    public Task UnloadAsync(string model, CancellationToken cancellationToken) => inner.UnloadAsync(model, cancellationToken);

    public Task<IReadOnlyList<ModelProvider>> GetProvidersAsync(
        IReadOnlyDictionary<string, string>? keyNames, CancellationToken cancellationToken) => inner.GetProvidersAsync(keyNames, cancellationToken);

    public Task SaveKeyAsync(string provider, string keyName, string key, CancellationToken cancellationToken) =>
        inner.SaveKeyAsync(provider, keyName, key, cancellationToken);

    private Task MakeRoomAsync(ModelServer server) => server.SharesCard ? host.StopAsync() : Task.CompletedTask;
}
