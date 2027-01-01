using System.Text.Json;
using AudioBookGenerator.Data.Tools;

namespace AudioBookGenerator.Data.Models;

/// <summary>The text models, through <c>ait-cli-llm</c>.</summary>
internal sealed class LanguageModel(Tool tool, Ollama ollama) : ILanguageModel
{
    public const string Program = "ait-cli-llm";

    /// <summary>The tool asks again after an answer that breaks the schema. Each try can cost money.</summary>
    private const int SchemaRetries = 5;

    private const string NoThought = "none";

    /// <summary>From Ollama, which refuses each level for such a model.</summary>
    private const string CannotThink = "does not support thinking";

    public Task<IReadOnlyList<ModelProvider>> GetProvidersAsync(
        IReadOnlyDictionary<string, string>? keyNames, CancellationToken cancellationToken) =>
        Keys.ListAsync(tool, keyNames, cancellationToken);

    public Task SaveKeyAsync(string provider, string keyName, string key, CancellationToken cancellationToken) =>
        Keys.SaveAsync(tool, provider, keyName, key, cancellationToken);

    public async Task<IReadOnlyList<string>> GetModelsAsync(
        string provider, string address, string keyName, CancellationToken cancellationToken)
    {
        string[] host = HostOf(provider, address) is { } server ? ["--host", server] : [];
        string[] arguments = ["models", provider, .. host, .. Keys.Argument(keyName), "--json", "--timeout-seconds", "15"];
        ModelList list = await tool.RunAsync(arguments, input: "", ToolJson.Default.ModelList, cancellationToken);
        return [.. list.Ids.Order(StringComparer.OrdinalIgnoreCase)];
    }

    public Task<string> AskAsync(ModelServer server, ModelQuestion question, CancellationToken cancellationToken)
    {
        TextRequest request = RequestOf(server, question.Text, question.Job) with
        {
            Instructions = question.Instructions,
            Schema = TextRequest.Shape.From(question.Shape),
            SchemaRetries = SchemaRetries,
        };

        return RunAsync(request, cancellationToken);
    }

    public Task<string> SendAsync(ModelServer server, string prompt, CancellationToken cancellationToken) =>
        RunAsync(RequestOf(server, prompt, ModelJob.Test), cancellationToken);

    public async Task UnloadAsync(string model, CancellationToken cancellationToken)
    {
        // The command of Ollama starts Ollama when it is off.
        if (await AnswersAsync(cancellationToken))
        {
            await ollama.UnloadAsync(model, cancellationToken);
        }
    }

    private async Task<bool> AnswersAsync(CancellationToken cancellationToken)
    {
        try
        {
            await GetModelsAsync(ModelProvider.Ollama, address: "", keyName: "", cancellationToken);
            return true;
        }
        catch (Exception ex) when (ex is DataException or HttpRequestException)
        {
            return false;
        }
    }

    private static TextRequest RequestOf(ModelServer server, string prompt, ModelJob job) => new(
        server.Provider,
        HostOf(server.Provider, server.Address),
        Keys.Value(server.KeyName),
        server.Model,
        EffortOf(server.Provider, server.Thinking.GetValueOrDefault(job)),
        Instructions: null,
        prompt,
        Schema: null,
        SchemaRetries: null);

    private async Task<string> RunAsync(TextRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return await RunOnceAsync(request, cancellationToken);
        }
        catch (DataException ex) when (request.Effort != NoThought && ex.Message.Contains(CannotThink, StringComparison.Ordinal))
        {
            return await RunOnceAsync(request with { Effort = NoThought }, cancellationToken);
        }
    }

    private async Task<string> RunOnceAsync(TextRequest request, CancellationToken cancellationToken)
    {
        // A local model can think for minutes about one passage.
        string[] arguments = ["request", "--json", "--timeout-seconds", "900"];
        string input = JsonSerializer.Serialize(request, ToolJson.Default.TextRequest);
        TextAnswer answer = await tool.RunAsync(arguments, input, ToolJson.Default.TextAnswer, cancellationToken);
        return answer.Text is { Length: > 0 } text ? text : throw new DataException("The model gave an empty answer.", innerException: null);
    }

    /// <summary>Null for an empty address: the tool then takes the same server as the command of Ollama.</summary>
    private static string? HostOf(string provider, string address) =>
        ModelProvider.IsOwnServer(provider) && !string.IsNullOrWhiteSpace(address) ? ServerAddress.Check(address, "text model server") : null;

    /// <summary>The tool refuses a level that the provider does not have, so the lowest one depends on the provider. Null sends none.</summary>
    private static string? EffortOf(string provider, ThinkingLevel level) => (level, provider) switch
    {
        (ThinkingLevel.High, _) => "high",
        (ThinkingLevel.Medium, _) => "medium",
        (ThinkingLevel.Low, _) or (ThinkingLevel.Minimal, "anthropic") => "low",
        (ThinkingLevel.Minimal, "google") => "minimal",
        (ThinkingLevel.Minimal, _) => NoThought,
        _ => null,
    };
}
