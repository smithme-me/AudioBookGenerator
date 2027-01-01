using AudioBookGenerator.Core.Voices;
using AudioBookGenerator.Data;
using AudioBookGenerator.Tests;

namespace AudioBookGenerator.Core.Tests;

public sealed class GraphicsCardTests
{
    private static readonly SpeechServer s_managed = new();
    private static readonly SpeechServer s_hosted = new() { IsManaged = false, Address = "http://192.0.2.10:8000" };
    private static readonly ModelServer s_text = new("ollama", "", "qwen3:8b") { SharesCard = true };
    private static readonly SpeechServers s_servers = new(s_managed, s_managed);

    private readonly FakeSpeechModel _speech = new();
    private readonly FakeLanguageModel _text = new();
    private readonly FakeServerManager _manager;
    private readonly SpeechHost _host;
    private readonly SharedCardModel _shared;

    public GraphicsCardTests()
    {
        _manager = new FakeServerManager(_speech);
        _host = new SpeechHost(_speech, _text, _manager, TimeProvider.System);
        _shared = new SharedCardModel(_text, _host);
        _text.Unload = m => _manager.Commands.Add($"unload {m}");
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private Task<SpeechEndpoint> StartAsync(SpeechServers servers) => _host.EnsureAsync(servers, SpeechKind.Clone, () => { }, Token);

    [Theory]
    [InlineData("ollama", "", "qwen3:8b", true)]
    [InlineData("ollama", " ", "cloud", true)]
    [InlineData("ollama", "", "", true)]
    [InlineData("ollama", "http://localhost:11434", "qwen3:8b", false)]
    [InlineData("ollama", "", "glm-5.2:cloud", false)]
    [InlineData("ollama", "", "gpt-oss:120b-Cloud", false)]
    [InlineData("anthropic", "", "claude", false)]
    public void Only_a_model_of_the_Ollama_without_an_address_shares_the_card(string provider, string address, string model, bool canShare) =>
        Assert.Equal(canShare, GraphicsCard.CanShare(new ModelServer(provider, address, model), s_servers));

    [Fact]
    public void The_app_must_start_one_of_the_speech_servers()
    {
        Assert.True(GraphicsCard.CanShare(s_text, new SpeechServers(s_managed, s_hosted)));
        Assert.True(GraphicsCard.CanShare(s_text, new SpeechServers(s_hosted, s_managed)));
        Assert.False(GraphicsCard.CanShare(s_text, new SpeechServers(s_hosted, s_hosted)));
    }

    [Fact]
    public async Task The_text_model_leaves_before_a_speech_server_starts_and_not_when_it_already_runs()
    {
        SpeechServers servers = s_servers with { TextModel = "qwen3:8b" };

        await StartAsync(servers);
        await StartAsync(servers);

        Assert.Equal(["unload qwen3:8b", "start Lines"], _manager.Commands);
    }

    [Fact]
    public async Task A_question_stops_the_speech_server_once()
    {
        await StartAsync(s_servers);

        await _shared.SendAsync(s_text, "Hi", Token);
        await _shared.SendAsync(s_text, "Hi", Token);

        Assert.Equal(["start Lines", "stop Lines"], _manager.Commands);
        Assert.Equal(2, _text.Prompts.Count);
    }

    [Fact]
    public async Task Without_a_shared_card_both_stay()
    {
        await StartAsync(s_servers);

        await _shared.SendAsync(s_text with { SharesCard = false }, "Hi", Token);

        Assert.Equal(["start Lines"], _manager.Commands);
        Assert.Null(_host.ReserveFor(s_text with { SharesCard = false }));
    }

    [Fact]
    public void A_text_job_and_a_speech_job_cannot_share_the_card_at_the_same_time()
    {
        using IDisposable? text = _host.ReserveFor(s_text);

        DataException error = Assert.Throws<DataException>(_host.Reserve);

        Assert.Contains("graphics card", error.Message, StringComparison.Ordinal);
    }
}
