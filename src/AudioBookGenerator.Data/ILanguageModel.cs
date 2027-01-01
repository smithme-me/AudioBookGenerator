namespace AudioBookGenerator.Data;

/// <summary>The text models of all providers.</summary>
public interface ILanguageModel : IModelKeys
{
    /// <param name="provider">The id.</param>
    /// <param name="address">Only for a provider that is a server of the user.</param>
    /// <param name="keyName">Empty for the default key.</param>
    /// <param name="cancellationToken">Ends the request.</param>
    /// <exception cref="DataException">The address is not valid, there is no key, or the provider refused.</exception>
    /// <exception cref="HttpRequestException">There is no answer.</exception>
    Task<IReadOnlyList<string>> GetModelsAsync(string provider, string address, string keyName, CancellationToken cancellationToken);

    /// <summary>The JSON text of the answer. A model can break the shape, so the caller still checks it.</summary>
    /// <exception cref="DataException">The provider refused, or gave no complete answer.</exception>
    /// <exception cref="HttpRequestException">There is no answer.</exception>
    Task<string> AskAsync(ModelServer server, ModelQuestion question, CancellationToken cancellationToken);

    /// <summary>The answer to a prompt of the user, as the model wrote it.</summary>
    /// <exception cref="DataException">The provider refused, or gave no complete answer.</exception>
    /// <exception cref="HttpRequestException">There is no answer.</exception>
    Task<string> SendAsync(ModelServer server, string prompt, CancellationToken cancellationToken);
}
