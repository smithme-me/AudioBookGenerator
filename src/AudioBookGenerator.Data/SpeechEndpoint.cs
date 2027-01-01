namespace AudioBookGenerator.Data;

/// <summary>Where a speech model is.</summary>
/// <param name="Address">Only for a server of the user.</param>
/// <param name="Model">Its name there.</param>
public sealed record SpeechEndpoint(string Address, string Model)
{
    public string Provider { get; init; } = ModelProvider.Vllm;

    /// <summary>Empty for the default key of the provider.</summary>
    public string KeyName { get; init; } = "";

    /// <summary>A provider on the internet permits only a few requests at a time.</summary>
    public bool IsRemote => !ModelProvider.IsOwnServer(Provider);

    /// <summary>The model takes a task in plain words, makes a voice from a description, and copies one from a sample.</summary>
    public bool IsPromptDriven => Provider == ModelProvider.OpenRouter && HasPromptDrivenName;

    private bool HasPromptDrivenName =>
        Model.StartsWith("qwen/qwen-audio-", StringComparison.OrdinalIgnoreCase) && Model.EndsWith("-tts-next", StringComparison.OrdinalIgnoreCase);
}
