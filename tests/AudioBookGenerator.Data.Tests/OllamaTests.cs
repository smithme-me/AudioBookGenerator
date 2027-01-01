using AudioBookGenerator.Data.Models;
using AudioBookGenerator.Data.Tools;
using AudioBookGenerator.Platform;
using AudioBookGenerator.Tests;

namespace AudioBookGenerator.Data.Tests;

public sealed class OllamaTests
{
    private const string Header = "NAME    ID    SIZE    PROCESSOR    CONTEXT    UNTIL\n";
    private const string Other = "gemma:2b    0a1b    2 GB    100% GPU    4096    4 minutes from now\n";

    /// <summary>Ollama answers.</summary>
    private readonly FakePrograms _programs = new() { Result = new ProgramResult(0, """{"models":[]}""", "") };

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private IEnumerable<string> Commands => _programs.Runs.Select(r => string.Join(' ', r));

    private Task UnloadAsync(string model, TimeProvider time) =>
        new LanguageModel(new Tool(_programs, LanguageModel.Program), new Ollama(_programs, time)).UnloadAsync(model, Token);

    /// <summary>Each look at the loaded models gives the next list; the last one stays.</summary>
    private void Load(params string[] lists)
    {
        int look = 0;
        _programs.UserAnswers = a => new ProgramResult(0, a[0] == "ps" ? Header + lists[Math.Min(look++, lists.Length - 1)] : "", "");
    }

    private static string Row(string name) => $"{name}    9f8e    6 GB    100% GPU    8192    4 minutes from now\r\n";

    [Theory]
    [InlineData("qwen3", "qwen3:latest")]
    [InlineData("qwen3:8b", "qwen3:8b")]
    [InlineData("hf.co/Maker/Model:Q4", "hf.co/maker/model:Q4")]
    public async Task The_wait_ends_when_the_model_is_gone(string model, string loaded)
    {
        Load(Other + Row(loaded), Other + Row(loaded), Other);

        await UnloadAsync(model, TimeProvider.System);

        Assert.Equal(["ollama ps", $"ollama stop {loaded}", "ollama ps", "ollama ps"], Commands);
    }

    [Theory]
    [InlineData("qwen3:8b")]
    [InlineData("gemma")]
    [InlineData("--help")]
    [InlineData("")]
    [InlineData("NAME")]
    public async Task A_model_that_is_not_loaded_is_left_alone(string model)
    {
        Load(Other + "\n  \n");

        await UnloadAsync(model, TimeProvider.System);

        Assert.Equal(["ollama ps"], Commands);
    }

    [Theory]
    [InlineData(5)]
    [InlineData(1)]
    [InlineData(ProgramResult.NotFound)]
    public async Task An_Ollama_that_does_not_answer_is_not_started(int exitCode)
    {
        _programs.Result = new ProgramResult(exitCode, "", "error: no connection");

        await UnloadAsync("qwen3", TimeProvider.System);

        Assert.Equal(["models", "ollama", "--json", "--timeout-seconds", "15"], Assert.Single(_programs.OwnRuns).Arguments);
        Assert.Empty(Commands);
    }

    [Fact]
    public async Task A_missing_command_changes_nothing()
    {
        _programs.UserAnswers = _ => new ProgramResult(ProgramResult.NotFound, "", "");

        await UnloadAsync("qwen3", TimeProvider.System);

        Assert.Equal(["ollama ps"], Commands);
    }

    [Fact]
    public async Task A_refused_stop_ends_the_wait()
    {
        _programs.UserAnswers = a => a[0] == "ps" ? new ProgramResult(0, Header + Row("qwen3:latest"), "") : new ProgramResult(1, "", "Error: no");

        await UnloadAsync("qwen3", TimeProvider.System);

        Assert.Equal(["ollama ps", "ollama stop qwen3:latest"], Commands);
    }

    [Fact]
    public async Task A_model_that_stays_does_not_hold_the_job_forever()
    {
        Load(Row("qwen3:latest"));

        Task unload = UnloadAsync("qwen3", new FastTime());

        await unload.WaitAsync(TimeSpan.FromSeconds(10), Token);
        Assert.Equal(["ollama ps", "ollama stop qwen3:latest"], Commands.Take(2));
    }

    [Fact]
    public async Task A_cancel_of_the_caller_ends_the_wait_as_a_cancel()
    {
        using var cancel = new CancellationTokenSource();
        Load(Row("qwen3:latest"));
        var ollama = new Ollama(_programs, TimeProvider.System);
        Task unload = ollama.UnloadAsync("qwen3", cancel.Token);

        await cancel.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => unload);
    }
}
