namespace AudioBookGenerator.Data;

/// <summary>Who runs a model.</summary>
/// <param name="Id">The name in the settings, such as <c>anthropic</c>.</param>
/// <param name="HasKey">There is an API key for it on this computer.</param>
public sealed record ModelProvider(string Id, bool HasKey)
{
    /// <summary>For text.</summary>
    public const string Ollama = "ollama";

    /// <summary>For speech, with vLLM-Omni.</summary>
    public const string Vllm = "vllm";

    public const string OpenRouter = "openrouter";

    private const string Kokoro = "kokoro";

    /// <summary>True for a server of the user: it has an address, and a key only if the user wants that.</summary>
    public static bool IsOwnServer(string id) => id is Ollama or Vllm or Kokoro;
}
