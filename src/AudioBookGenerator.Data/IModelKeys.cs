namespace AudioBookGenerator.Data;

/// <summary>The API keys of the providers, in the key store of the OS. The app never reads a key.</summary>
public interface IModelKeys
{
    /// <summary>All providers, also those without a key.</summary>
    /// <param name="keyNames">The name of the key for each provider. One that is not here uses its default key.</param>
    /// <param name="cancellationToken">Ends the request.</param>
    /// <exception cref="DataException">The list cannot be read, or a name is not valid.</exception>
    Task<IReadOnlyList<ModelProvider>> GetProvidersAsync(IReadOnlyDictionary<string, string>? keyNames, CancellationToken cancellationToken);

    /// <param name="provider">The id.</param>
    /// <param name="keyName">Empty for the default key, which all programs that use AiTaskCli share.</param>
    /// <param name="key">Replaces the key that has this name.</param>
    /// <param name="cancellationToken">Ends the request.</param>
    /// <exception cref="DataException">The key store refused.</exception>
    Task SaveKeyAsync(string provider, string keyName, string key, CancellationToken cancellationToken);
}
