using AudioBookGenerator.Data;

namespace AudioBookGenerator.Tests;

/// <summary>Finds Malin in each passage that has her quote, unless a test sets other answers.</summary>
internal sealed class FakeLanguageModel : ILanguageModel
{
    public const string Quote = "Malin had short black hair";

    /// <summary>The description of <see cref="Voice"/>.</summary>
    public const string VoiceText = "A female voice, 29 years old. The voice is slightly raspy. It speaks fast. The mood is stern.";

    /// <summary>A complete answer about a voice.</summary>
    public const string Voice = """
        {"speaks":"person","gender":"female","age":29,"accent":"","mood":"stern","details":"","qualities":{
          "Pitch":"medium","Brightness":"medium","Roughness":"slightly raspy","Breath":"medium","Nasality":"medium",
          "Speed":"fast","Volume":"medium","Energy":"medium","Expression":"medium"}}
        """;

    private static readonly string[] s_fields = ["Hair", "Role", "Build", "Personality"];

    private readonly TaskCompletionSource _firstQuestion = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public List<ModelQuestion> Questions { get; } = [];

    /// <summary>A run first works in the background, so a test must wait for its first question.</summary>
    public Task FirstQuestion => _firstQuestion.Task;

    /// <summary>Of each provider.</summary>
    public List<string> Models { get; } = ["gemma", "qwen"];

    public List<ModelProvider> Providers { get; } =
        [new("anthropic", HasKey: true), new("ollama", HasKey: false), new("google", HasKey: false)];

    public List<(string Provider, string Name, string Key)> Keys { get; } = [];

    /// <summary>The provider of each request for the models.</summary>
    public List<string> Asked { get; } = [];

    public List<ModelServer> Servers { get; } = [];

    /// <summary>Called for each model that must leave the graphics card.</summary>
    public Action<string> Unload { get; set; } = _ => { };

    /// <summary>What the user sent.</summary>
    public List<string> Prompts { get; } = [];

    public Func<ModelQuestion, string> Answer { get; set; } = q => q.ShapeName switch
    {
        "profile" => ProfileOf("""{"Role":"Scout","Species":"Human","Hair":"short black hair","Eyes":""}"""),
        "personas" => """{"personas":[]}""",
        "names" => """{"names":[{"word":"Malin","kind":"person","fullName":"Malin"}]}""",
        "character" => CharacterAnswer(q),
        _ => PassageAnswer(q),
    };

    /// <summary>Thrown by the next calls.</summary>
    public Exception? Error { get; set; }

    /// <summary>An answer waits for this, so that a test decides when it arrives.</summary>
    public Task Gate { get; set; } = Task.CompletedTask;

    /// <summary>The next request for the models waits for it.</summary>
    public Task ModelsGate { get; set; } = Task.CompletedTask;

    /// <param name="fields">The texts, as a JSON object.</param>
    public static string ProfileOf(string fields) => $$"""{"fields":{{fields}},"voice":{{Voice}}}""";

    public Task<IReadOnlyList<ModelProvider>> GetProvidersAsync(
        IReadOnlyDictionary<string, string>? keyNames, CancellationToken cancellationToken) =>
        Error is null ? Task.FromResult<IReadOnlyList<ModelProvider>>([.. Providers.Select(p => With(p, keyNames))]) : throw Error;

    private ModelProvider With(ModelProvider provider, IReadOnlyDictionary<string, string>? keyNames)
    {
        string name = keyNames?.GetValueOrDefault(provider.Id) ?? "";
        return name.Length == 0 ? provider : provider with { HasKey = Keys.Any(k => (k.Provider, k.Name) == (provider.Id, name)) };
    }

    public Task SaveKeyAsync(string provider, string keyName, string key, CancellationToken cancellationToken)
    {
        Keys.Add((provider, keyName, key));
        return Error is null ? Task.CompletedTask : throw Error;
    }

    public async Task<IReadOnlyList<string>> GetModelsAsync(string provider, string address, string keyName, CancellationToken cancellationToken)
    {
        Asked.Add(provider);
        string[] models = [.. Models];
        await ModelsGate;
        return Error is null ? models : throw Error;
    }

    public async Task<string> AskAsync(ModelServer server, ModelQuestion question, CancellationToken cancellationToken)
    {
        Questions.Add(question);
        Servers.Add(server);
        _firstQuestion.TrySetResult();
        await Gate.WaitAsync(cancellationToken);
        return Error is null ? Answer(question) : throw Error;
    }

    public async Task<string> SendAsync(ModelServer server, string prompt, CancellationToken cancellationToken)
    {
        Prompts.Add(prompt);
        Servers.Add(server);
        await Gate.WaitAsync(cancellationToken);
        return Error is null ? $"{server.Model} got: {prompt}" : throw Error;
    }

    public Task UnloadAsync(string model, CancellationToken cancellationToken)
    {
        Unload(model);
        return Task.CompletedTask;
    }

    private static string Facts(ModelQuestion question)
    {
        IEnumerable<string> facts = s_fields.Select(f => $$"""{"field":"{{f}}","value":"{{f}} of Malin","quote":"{{Quote}}"}""");
        return question.Text.Contains(Quote, StringComparison.Ordinal) ? string.Join(",", facts) : "";
    }

    private static string CharacterAnswer(ModelQuestion question) => $$"""{"aliases":[],"facts":[{{Facts(question)}}]}""";

    private static string PassageAnswer(ModelQuestion question)
    {
        string facts = Facts(question);
        string people = facts.Length > 0 ? $$"""{"name":"Malin","aliases":[],"facts":[{{facts}}]}""" : "";
        return $$"""{"characters":[{{people}}]}""";
    }
}
