using System.Text.Json;
using AudioBookGenerator.Data.Tools;

namespace AudioBookGenerator.Data.Models;

/// <summary>The text models, through <c>ait-cli-llm</c>.</summary>
internal sealed class LanguageModel(Tool tool) : ILanguageModel
{
    public const string Program = "ait-cli-llm";

    /// <summary>The tool asks again after an answer that breaks the schema. Each try can cost money.</summary>
    private const int SchemaRetries = 5;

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
        TextRequest request = RequestOf(server, question.Text, question.IsQuick) with
        {
            Instructions = question.Instructions,
            Schema = TextRequest.Shape.From(question.Shape),
            SchemaRetries = SchemaRetries,
        };

        return RunAsync(request, cancellationToken);
    }

    public Task<string> SendAsync(ModelServer server, string prompt, CancellationToken cancellationToken) =>
        RunAsync(RequestOf(server, prompt, isQuick: false), cancellationToken);

    private static TextRequest RequestOf(ModelServer server, string prompt, bool isQuick) => new(
        server.Provider,
        HostOf(server.Provider, server.Address),
        Keys.Value(server.KeyName),
        server.Model,
        EffortOf(server.Provider, isQuick),
        Instructions: null,
        prompt,
        Schema: null,
        SchemaRetries: null);

    private async Task<string> RunAsync(TextRequest request, CancellationToken cancellationToken)
    {
        // A local model can think for minutes about one passage.
        string[] arguments = ["request", "--json", "--timeout-seconds", "900"];
        string input = JsonSerializer.Serialize(request, ToolJson.Default.TextRequest);
        TextAnswer answer = await tool.RunAsync(arguments, input, ToolJson.Default.TextAnswer, cancellationToken);
        return answer.Text is { Length: > 0 } text ? text : throw new DataException("The model gave an empty answer.", innerException: null);
    }

    private static string? HostOf(string provider, string address) =>
        ModelProvider.IsOwnServer(provider) ? ServerAddress.Check(address, "text model server") : null;

    /// <summary>The lowest level that the provider has: the tool refuses a level that it does not have.</summary>
    private static string EffortOf(string provider, bool isQuick) => provider switch
    {
        _ when !isQuick => "low",
        "anthropic" => "low",
        "google" => "minimal",
        _ => "none",
    };
}
