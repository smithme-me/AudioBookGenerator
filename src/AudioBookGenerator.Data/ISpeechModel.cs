namespace AudioBookGenerator.Data;

public interface ISpeechModel : IModelKeys
{
    /// <summary>The name of the model on the server. Null when no server answers there.</summary>
    /// <exception cref="DataException">The address is not valid.</exception>
    Task<string?> FindModelAsync(string address, string keyName, CancellationToken cancellationToken);

    /// <summary>All models of the provider, also those that this app cannot use.</summary>
    /// <param name="provider">The id.</param>
    /// <param name="address">Only for a provider that is a server of the user.</param>
    /// <param name="keyName">Empty for the default key.</param>
    /// <param name="cancellationToken">Ends the request.</param>
    /// <exception cref="DataException">The address is not valid, there is no key, or the provider refused.</exception>
    /// <exception cref="HttpRequestException">There is no answer.</exception>
    Task<IReadOnlyList<string>> GetModelsAsync(string provider, string address, string keyName, CancellationToken cancellationToken);

    /// <summary>Says the text in a new voice. The same description and text with another seed give another voice.</summary>
    /// <returns>A WAV file.</returns>
    /// <exception cref="DataException">The server refused.</exception>
    /// <exception cref="HttpRequestException">There is no answer.</exception>
    Task<byte[]> DesignAsync(SpeechEndpoint server, string description, string text, int seed, CancellationToken cancellationToken);

    /// <summary>Says the text in the voice of the clip, with the language and the style of the settings. The caller sets the pace.</summary>
    /// <returns>A WAV file.</returns>
    /// <exception cref="DataException">The server refused.</exception>
    /// <exception cref="HttpRequestException">There is no answer.</exception>
    Task<byte[]> SpeakAsync(SpeechEndpoint server, VoiceClip voice, VoiceSettings settings, string text, CancellationToken cancellationToken);
}
