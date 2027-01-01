using System.Text.Json;
using AudioBookGenerator.Data.Speech;
using AudioBookGenerator.Data.Tools;
using AudioBookGenerator.Platform;
using AudioBookGenerator.Tests;

namespace AudioBookGenerator.Data.Tests;

public sealed class SpeechModelTests : IDisposable
{
    private static readonly SpeechEndpoint s_server = new("http://127.0.0.1:8880", "Qwen/Base");

    private readonly TemporaryFolder _folder = new();
    private readonly SpeakingPrograms _programs = new();
    private readonly SpeechModel _model;

    public SpeechModelTests() => _model = new SpeechModel(new Tool(_programs, SpeechModel.Program), WorkFolder, new FastTime());

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private string WorkFolder => Path.Combine(_folder.FullPath, "Speech");

    public void Dispose() => _folder.Dispose();

    /// <summary>Writes a sound to the file that the arguments name, as the real tool does.</summary>
    private sealed class SpeakingPrograms : IPrograms
    {
        public ProgramResult Result { get; set; } = new(0, "", "");

        public IReadOnlyList<string> Arguments { get; private set; } = [];

        public string Input { get; private set; } = "";

        public Task<ProgramResult> RunAsync(string program, IReadOnlyList<string> arguments, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("The speech model uses no program of the user.");

        public async Task<ProgramResult> RunOwnAsync(
            string program, IReadOnlyList<string> arguments, string input, CancellationToken cancellationToken)
        {
            Assert.Equal("ait-cli-tts", program);
            Arguments = arguments;
            Input = input;
            if (Result.Succeeded && arguments is ["request", "--output", var file, ..])
            {
                await File.WriteAllBytesAsync(file, "sound"u8.ToArray(), cancellationToken);
            }

            return Result;
        }
    }

    [Theory]
    [InlineData("""{"models":[{"id":"Qwen/Base"},{"id":"other"}]}""", "Qwen/Base")]
    [InlineData("""{"models":[]}""", null)]
    [InlineData("""{"models":null}""", null)]
    public async Task The_server_tells_its_model(string output, string? model)
    {
        _programs.Result = new ProgramResult(0, output, "");

        Assert.Equal(model, await _model.FindModelAsync("http://127.0.0.1:8880/", keyName: "", Token));

        string[] expected = ["models", "vllm", "--host", "http://127.0.0.1:8880", "--json", "--timeout-seconds", "5"];
        Assert.Equal(expected, _programs.Arguments);
    }

    [Fact]
    public async Task A_server_that_does_not_answer_has_no_model()
    {
        _programs.Result = new ProgramResult(5, "", "error: refused");

        Assert.Null(await _model.FindModelAsync(s_server.Address, keyName: "", Token));
    }

    [Fact]
    public async Task An_address_that_is_not_a_web_address_is_refused() =>
        await Assert.ThrowsAsync<DataException>(() => _model.FindModelAsync("", keyName: "", Token));

    [Fact]
    public async Task A_new_voice_is_asked_for_with_its_description()
    {
        byte[] sound = await _model.DesignAsync(s_server with { Model = "Qwen/VoiceDesign" }, "A low voice.", "Hello.", 42, Token);

        Assert.Equal("sound"u8.ToArray(), sound);
        Assert.Equal(
            """{"provider":"vllm","host":"http://127.0.0.1:8880","model":"Qwen/VoiceDesign","input":"Hello.","format":"wav","lang"""
            + """uage":"Auto","instructions":"A low voice.","params":{"task_type":"VoiceDesign","seed":42}}""",
            _programs.Input);

        Assert.Empty(Directory.GetFiles(WorkFolder));
    }

    [Fact]
    public async Task A_line_goes_out_with_the_sample_and_its_words()
    {
        var settings = new VoiceSettings { Pace = 85, Language = "English" };

        await _model.SpeakAsync(s_server, new VoiceClip([1, 2, 3], "I am Malin."), settings, "Hello.", Token);

        Assert.Equal(
            """{"provider":"vllm","host":"http://127.0.0.1:8880","model":"Qwen/Base","input":"Hello.","format":"wav","language":"English","par"""
            + """ams":{"task_type":"Base","ref_audio":"data:audio/wav;base64,AQID","ref_text":"I am Malin."}}""",
            _programs.Input);
    }

    [Fact]
    public async Task A_line_without_the_style_goes_out_with_the_sample_and_not_with_its_words()
    {
        var settings = new VoiceSettings { CopiesStyle = false };

        await _model.SpeakAsync(s_server, new VoiceClip([1, 2, 3], "I am Malin."), settings, "Hello.", Token);

        using var request = JsonDocument.Parse(_programs.Input);
        JsonElement fields = request.RootElement.GetProperty("params");
        Assert.True(fields.GetProperty("x_vector_only_mode").GetBoolean());
        Assert.False(fields.TryGetProperty("ref_text", out _));
    }

    [Fact]
    public async Task A_refusal_gives_the_words_of_the_server_and_leaves_no_file()
    {
        _programs.Result = new ProgramResult(4, "", "error: the provider returned HTTP 400: Input is too long.");

        DataException error = await Assert.ThrowsAsync<DataException>(() => _model.DesignAsync(s_server, "a", "b", 1, Token));

        Assert.Contains("400: Input is too long.", error.Message, StringComparison.Ordinal);
        Assert.Empty(Directory.GetFiles(WorkFolder));
    }
}
