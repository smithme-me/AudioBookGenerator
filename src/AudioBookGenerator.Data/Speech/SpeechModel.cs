using System.Text.Json;
using AudioBookGenerator.Data.Library;
using AudioBookGenerator.Data.Tools;

namespace AudioBookGenerator.Data.Speech;

/// <summary>Qwen3-TTS on a vLLM-Omni server, or a model of a provider, through <c>ait-cli-tts</c>.</summary>
/// <param name="tool">The program.</param>
/// <param name="workFolder">For the file of each sound until the app has read it.</param>
/// <param name="time">For the wait after too many requests.</param>
internal sealed class SpeechModel(Tool tool, string workFolder, TimeProvider time) : ISpeechModel
{
    public const string Program = "ait-cli-tts";

    private const string TooManyRequests = "HTTP 429";

    /// <summary>Each wait after too many requests is twice as long as the one before it.</summary>
    private static readonly TimeSpan[] s_waits = [.. Enumerable.Range(1, 5).Select(i => TimeSpan.FromSeconds(1 << i))];

    public async Task<string?> FindModelAsync(string address, string keyName, CancellationToken cancellationToken)
    {
        string[] arguments = ["models", ModelProvider.Vllm, "--host", Check(address), .. Keys.Argument(keyName), "--json", "--timeout-seconds", "5"];
        try
        {
            ModelList list = await tool.RunAsync(arguments, input: "", ToolJson.Default.ModelList, cancellationToken);
            return list.Ids.FirstOrDefault();
        }
        catch (HttpRequestException)
        {
            return null;
        }
    }

    public Task<IReadOnlyList<ModelProvider>> GetProvidersAsync(
        IReadOnlyDictionary<string, string>? keyNames, CancellationToken cancellationToken) =>
        Keys.ListAsync(tool, keyNames, cancellationToken);

    public Task SaveKeyAsync(string provider, string keyName, string key, CancellationToken cancellationToken) =>
        Keys.SaveAsync(tool, provider, keyName, key, cancellationToken);

    public async Task<IReadOnlyList<string>> GetModelsAsync(
        string provider, string address, string keyName, CancellationToken cancellationToken)
    {
        string[] host = ModelProvider.IsOwnServer(provider) ? ["--host", Check(address)] : [];
        string[] arguments = ["models", provider, .. host, .. Keys.Argument(keyName), "--json", "--timeout-seconds", "15"];
        ModelList list = await tool.RunAsync(arguments, input: "", ToolJson.Default.ModelList, cancellationToken);
        return [.. list.Ids.Order(StringComparer.OrdinalIgnoreCase)];
    }

    public Task<byte[]> DesignAsync(SpeechEndpoint server, string description, string text, int seed, CancellationToken cancellationToken)
    {
        if (server.IsPromptDriven)
        {
            return SendPromptAsync(server, SpeechPrompts.Design(description, text), fields: null, cancellationToken);
        }

        var fields = new SpeechRequest.ModelFields { TaskType = "VoiceDesign", Seed = seed };
        return SendAsync(OwnRequest(server, text, VoiceSettings.AnyLanguage, description, fields), cancellationToken);
    }

    public Task<byte[]> SpeakAsync(
        SpeechEndpoint server, VoiceClip voice, VoiceSettings settings, string text, CancellationToken cancellationToken)
    {
        string audio = "data:audio/wav;base64," + Convert.ToBase64String(voice.Audio);
        if (server.IsPromptDriven)
        {
            var reference = new SpeechRequest.Reference("input_audio", new SpeechRequest.AudioData(audio));
            var sample = new SpeechRequest.ModelFields { References = [reference] };
            return SendPromptAsync(server, SpeechPrompts.Speak(settings.Language, text), sample, cancellationToken);
        }

        // The server speaks a request with a seed alone, and the lines of a book go out together.
        var fields = new SpeechRequest.ModelFields
        {
            TaskType = "Base",
            RefAudio = audio,
            RefText = settings.CopiesStyle ? voice.Text : null,
            XVectorOnlyMode = settings.CopiesStyle ? null : true,
        };

        return SendAsync(OwnRequest(server, text, settings.Language, instructions: null, fields), cancellationToken);
    }

    /// <exception cref="DataException">The provider has another API, or a model that the app does not know.</exception>
    private static SpeechRequest OwnRequest(
        SpeechEndpoint server, string text, string language, string? instructions, SpeechRequest.ModelFields fields)
    {
        if (server.Provider != ModelProvider.Vllm)
        {
            throw new DataException($"The app cannot use the speech model {server.Model} of {server.Provider}.", innerException: null)
            {
                IsFinal = true,
            };
        }

        string host = Check(server.Address);
        return new SpeechRequest(
            server.Provider, host, Keys.Value(server.KeyName), server.Model, text, "wav", language, instructions, fields);
    }

    private async Task<byte[]> SendPromptAsync(
        SpeechEndpoint server, string input, SpeechRequest.ModelFields? fields, CancellationToken cancellationToken)
    {
        var request = new SpeechRequest(
            server.Provider, Host: null, Keys.Value(server.KeyName), server.Model, input, "wav", Language: null, Instructions: null, fields);

        foreach (TimeSpan wait in s_waits)
        {
            try
            {
                return await SendAsync(request, cancellationToken);
            }
            catch (DataException ex) when (ex.Message.Contains(TooManyRequests, StringComparison.Ordinal))
            {
                await Task.Delay(wait, time, cancellationToken);
            }
        }

        return await SendAsync(request, cancellationToken);
    }

    private async Task<byte[]> SendAsync(SpeechRequest request, CancellationToken cancellationToken)
    {
        const string Message = "The sound cannot be read";
        string file = Path.Combine(workFolder, Guid.NewGuid().ToString("N") + ".wav");
        FileGuard.Run(Message, () => Directory.CreateDirectory(workFolder));
        try
        {
            string[] arguments = ["request", "--output", file, "--timeout-seconds", "900"];
            await tool.RunAsync(arguments, JsonSerializer.Serialize(request, ToolJson.Default.SpeechRequest), cancellationToken);
            return await FileGuard.RunAsync(Message, () => File.ReadAllBytesAsync(file, cancellationToken));
        }
        finally
        {
            FileGuard.Run(Message, () => File.Delete(file));
        }
    }

    private static string Check(string address) => ServerAddress.Check(address, "speech server");
}
