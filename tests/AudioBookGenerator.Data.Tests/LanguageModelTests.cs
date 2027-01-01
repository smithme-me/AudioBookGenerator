using AudioBookGenerator.Data.Models;
using AudioBookGenerator.Data.Tools;
using AudioBookGenerator.Platform;
using AudioBookGenerator.Tests;

namespace AudioBookGenerator.Data.Tests;

public sealed class LanguageModelTests
{
    private static readonly ModelServer s_ollama = new("ollama", " http://192.0.2.10:11434/v1/ ", "qwen");

    private static readonly JsonShape s_shape = JsonShape.ObjectWith(new Dictionary<string, JsonShape>
    {
        ["eyes"] = JsonShape.OneOf(["blue", "brown"]),
        ["marks"] = JsonShape.ListOf(JsonShape.Text),
    });

    private readonly FakePrograms _programs = new() { Result = new ProgramResult(0, """{"provider":"ollama","text":"{}","usage":{}}""", "") };
    private readonly LanguageModel _model;

    public LanguageModelTests() => _model = Create(TimeProvider.System);

    private LanguageModel Create(TimeProvider time) => new(new Tool(_programs, LanguageModel.Program), new Ollama(_programs, time));

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private Task<string> AskAsync(ModelServer server, ModelJob job) =>
        _model.AskAsync(server, new ModelQuestion(job, "Rules", "Text – “x”", "profile", s_shape), Token);

    [Fact]
    public async Task A_question_goes_out_with_its_schema_and_the_answer_comes_back()
    {
        string answer = await AskAsync(s_ollama, ModelJob.WriteProfile);

        (string program, IReadOnlyList<string> arguments, string input) = Assert.Single(_programs.OwnRuns);
        Assert.Equal("{}", answer);
        Assert.Equal("ait-cli-llm", program);
        Assert.Equal(["request", "--json", "--timeout-seconds", "900"], arguments);
        Assert.StartsWith(
            """{"provider":"ollama","host":"http://192.0.2.10:11434","model":"qwen","instructions":"Rules",""",
            input,
            StringComparison.Ordinal);

        Assert.Contains("""{"eyes":{"type":"string","enum":["blue","brown"]}""", input, StringComparison.Ordinal);
        Assert.Contains("\"required\":[\"eyes\",\"marks\"],\"additionalProperties\":false", input, StringComparison.Ordinal);
        Assert.EndsWith("\"schemaRetries\":5}", input, StringComparison.Ordinal);
        Assert.DoesNotContain("null", input, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_prompt_of_the_user_goes_out_as_it_is_and_without_a_schema()
    {
        _programs.Result = new ProgramResult(0, """{"text":"Hello <b>"}""", "");

        string answer = await _model.SendAsync(s_ollama with { KeyName = "a" }, "--help \"x\"", Token);

        (_, IReadOnlyList<string> arguments, string input) = Assert.Single(_programs.OwnRuns);
        Assert.Equal("Hello <b>", answer);
        Assert.Equal(["request", "--json", "--timeout-seconds", "900"], arguments);
        Assert.Equal(
            """{"provider":"ollama","host":"http://192.0.2.10:11434","keyName":"a","model":"qwen","prompt":"--help \u0022x\u0022"}""",
            input);
    }

    [Theory]
    [InlineData("ollama", ThinkingLevel.High, "high")]
    [InlineData("anthropic", ThinkingLevel.Medium, "medium")]
    [InlineData("google", ThinkingLevel.Low, "low")]
    [InlineData("ollama", ThinkingLevel.Minimal, "none")]
    [InlineData("openai", ThinkingLevel.Minimal, "none")]
    [InlineData("google", ThinkingLevel.Minimal, "minimal")]
    [InlineData("anthropic", ThinkingLevel.Minimal, "low")]
    public async Task The_chosen_level_goes_out_as_one_that_the_provider_has(string provider, ThinkingLevel level, string effort)
    {
        await AskAsync(Thinking(s_ollama with { Provider = provider }, ModelJob.FindSpeakers, level), ModelJob.FindSpeakers);

        Assert.Contains($"\"effort\":\"{effort}\"", Assert.Single(_programs.OwnRuns).Input, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(ThinkingLevel.ModelDefault)]
    [InlineData((ThinkingLevel)99)]
    public async Task Without_a_chosen_level_the_model_decides(ThinkingLevel level)
    {
        await AskAsync(Thinking(s_ollama, ModelJob.WriteProfile, level), ModelJob.WriteProfile);

        Assert.DoesNotContain("effort", Assert.Single(_programs.OwnRuns).Input, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Each_job_has_its_own_level()
    {
        ModelServer server = Thinking(s_ollama, ModelJob.Test, ThinkingLevel.High);

        await AskAsync(server, ModelJob.WriteProfile);
        await _model.SendAsync(server, "Hi", Token);

        Assert.DoesNotContain("effort", _programs.OwnRuns.First().Input, StringComparison.Ordinal);
        Assert.Contains("\"effort\":\"high\"", _programs.OwnRuns.Last().Input, StringComparison.Ordinal);
    }

    private static ModelServer Thinking(ModelServer server, ModelJob job, ThinkingLevel level) =>
        server with { Thinking = new Dictionary<ModelJob, ThinkingLevel> { [job] = level } };

    [Fact]
    public async Task A_model_that_cannot_think_gets_the_question_again_without_thought()
    {
        var refused = new ProgramResult(4, "", "error: the provider returned HTTP 400: \"qwen\" does not support thinking");
        _programs.Answers = _ => _programs.OwnRuns.Count == 1 ? refused : _programs.Result;

        ModelServer server = Thinking(s_ollama, ModelJob.WriteProfile, ThinkingLevel.High);
        Assert.Equal("{}", await AskAsync(server, ModelJob.WriteProfile));

        string[] inputs = [.. _programs.OwnRuns.Select(r => r.Input)];
        Assert.Equal(2, inputs.Length);
        Assert.Equal(inputs[0].Replace("\"effort\":\"high\"", "\"effort\":\"none\"", StringComparison.Ordinal), inputs[1]);
    }

    [Theory]
    [InlineData(ThinkingLevel.Minimal, "\"qwen\" does not support thinking")]
    [InlineData(ThinkingLevel.High, "the model is not there")]
    public async Task A_refusal_that_less_thought_cannot_help_is_not_asked_again(ThinkingLevel level, string message)
    {
        _programs.Result = new ProgramResult(4, "", $"error: {message}");

        await Assert.ThrowsAsync<DataException>(() => AskAsync(Thinking(s_ollama, ModelJob.Test, level), ModelJob.Test));

        Assert.Single(_programs.OwnRuns);
    }

    [Fact]
    public async Task A_provider_on_the_internet_gets_no_address()
    {
        await AskAsync(new ModelServer("anthropic", "not an address", "claude"), ModelJob.WriteProfile);
        _programs.Result = new ProgramResult(0, """{"models":[]}""", "");
        await _model.GetModelsAsync("anthropic", "not an address", keyName: "", Token);

        Assert.DoesNotContain("host", _programs.OwnRuns.First().Input, StringComparison.Ordinal);
        Assert.Equal(["models", "anthropic", "--json", "--timeout-seconds", "15"], _programs.OwnRuns.Last().Arguments);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public async Task Without_an_address_the_tool_chooses_the_server(string address)
    {
        await AskAsync(s_ollama with { Address = address }, ModelJob.WriteProfile);
        _programs.Result = new ProgramResult(0, """{"models":[]}""", "");
        await _model.GetModelsAsync("ollama", address, keyName: "", Token);

        Assert.DoesNotContain("host", _programs.OwnRuns.First().Input, StringComparison.Ordinal);
        Assert.Equal(["models", "ollama", "--json", "--timeout-seconds", "15"], _programs.OwnRuns.Last().Arguments);
    }

    [Theory]
    [InlineData("192.0.2.10")]
    [InlineData("--json")]
    [InlineData("file:///c:/secret")]
    [InlineData("localhost:11434")]
    [InlineData("https://192.0.2.10/other/v1")]
    public async Task An_address_that_the_tool_cannot_use_is_refused(string address)
    {
        await Assert.ThrowsAsync<DataException>(() => _model.GetModelsAsync("ollama", address, keyName: "", Token));

        Assert.Empty(_programs.OwnRuns);
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("""{"text":""}""")]
    [InlineData("""{"text":[1]}""")]
    [InlineData("<html>Welcome</html>")]
    public async Task An_answer_without_a_text_gives_a_message(string output)
    {
        _programs.Result = new ProgramResult(0, output, "");

        DataException error = await Assert.ThrowsAsync<DataException>(() => AskAsync(s_ollama, ModelJob.WriteProfile));

        Assert.False(error.IsFinal);
    }

    [Theory]
    [InlineData(3, true)]
    [InlineData(4, false)]
    [InlineData(6, false)]
    [InlineData(8, true)]
    [InlineData(ProgramResult.NotFound, true)]
    public async Task A_failure_that_another_try_cannot_help_is_final(int code, bool isFinal)
    {
        _programs.Result = new ProgramResult(code, "", "warning: x\nerror: " + new string('y', 5000));

        DataException error = await Assert.ThrowsAsync<DataException>(() => AskAsync(s_ollama, ModelJob.WriteProfile));

        Assert.Equal(isFinal, error.IsFinal);
        Assert.DoesNotContain("warning", error.Message, StringComparison.Ordinal);
        Assert.InRange(error.Message.Length, 1, 300);
    }

    [Fact]
    public async Task No_response_is_an_error_of_the_network()
    {
        _programs.Result = new ProgramResult(5, "", "error: no response from the provider: timeout: connect");

        HttpRequestException error = await Assert.ThrowsAsync<HttpRequestException>(() => AskAsync(s_ollama, ModelJob.WriteProfile));

        Assert.Equal("no response from the provider: timeout: connect", error.Message);
    }

    [Fact]
    public async Task The_models_are_in_the_order_of_their_names()
    {
        _programs.Result = new ProgramResult(0, """{"models":[{"id":"qwen","name":null},{"id":null},{"id":"Gemma"}]}""", "");

        Assert.Equal(["Gemma", "qwen"], await _model.GetModelsAsync("ollama", "http://localhost:11434", keyName: "", Token));

        string[] expected = ["models", "ollama", "--host", "http://localhost:11434", "--json", "--timeout-seconds", "15"];
        Assert.Equal(expected, Assert.Single(_programs.OwnRuns).Arguments);
    }

    [Fact]
    public async Task The_list_of_the_keys_tells_the_providers()
    {
        _programs.Result = new ProgramResult(0, "anthropic   key store\r\nopenai      environment variable\n\nodd\ngoogle      no key", "");

        ModelProvider[] expected = [new("anthropic", HasKey: true), new("openai", HasKey: true), new("google", HasKey: false)];
        Assert.Equal(expected, await _model.GetProvidersAsync(keyNames: null, Token));
    }

    [Fact]
    public async Task A_provider_with_a_key_name_shows_if_that_key_is_there()
    {
        const string Default = "anthropic  no key\ngoogle  key store";
        const string Named = "anthropic  key store\ngoogle  no key";
        _programs.Answers = a => new ProgramResult(0, a.Contains("--key-name=app1") ? Named : Default, "");
        var names = new Dictionary<string, string> { ["anthropic"] = "app1", ["gone"] = "app1", ["openai"] = "" };

        Assert.Equal([new("anthropic", HasKey: true), new("google", HasKey: true)], await _model.GetProvidersAsync(names, Token));
        Assert.Equal(2, _programs.OwnRuns.Count);
    }

    [Theory]
    [InlineData("", new[] { "key", "set", "google" })]
    [InlineData("app1", new[] { "key", "set", "google", "--key-name=app1" })]
    [InlineData("--help", new[] { "key", "set", "google", "--key-name=--help" })]
    public async Task A_key_goes_to_the_input_and_only_its_name_to_the_arguments(string name, string[] expected)
    {
        await _model.SaveKeyAsync("google", name, "a-secret", Token);

        (_, IReadOnlyList<string> arguments, string input) = Assert.Single(_programs.OwnRuns);
        Assert.Equal(expected, arguments);
        Assert.Equal("a-secret", input);
    }

    [Fact]
    public async Task A_named_key_is_used_for_the_models_and_for_the_question()
    {
        _programs.Result = new ProgramResult(0, """{"models":[],"text":"{}"}""", "");

        await _model.GetModelsAsync("google", "", "app1", Token);
        await AskAsync(new ModelServer("google", "", "gemini") { KeyName = "app1" }, ModelJob.WriteProfile);

        Assert.Equal(["models", "google", "--key-name=app1", "--json", "--timeout-seconds", "15"], _programs.OwnRuns.First().Arguments);
        Assert.Contains("\"keyName\":\"app1\"", _programs.OwnRuns.Last().Input, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_default_key_has_no_name_in_the_question()
    {
        _programs.Result = new ProgramResult(0, """{"text":"{}"}""", "");

        await AskAsync(new ModelServer("google", "", "gemini"), ModelJob.WriteProfile);

        Assert.DoesNotContain("keyName", Assert.Single(_programs.OwnRuns).Input, StringComparison.Ordinal);
    }
}
