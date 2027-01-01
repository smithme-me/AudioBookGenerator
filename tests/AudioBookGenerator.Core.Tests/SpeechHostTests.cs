using AudioBookGenerator.Core.Voices;
using AudioBookGenerator.Data;
using AudioBookGenerator.Tests;

namespace AudioBookGenerator.Core.Tests;

public sealed class SpeechHostTests
{
    private const string Hosted = "https://192.0.2.10";

    private static readonly SpeechServers s_managed = new(new SpeechServer(), new SpeechServer());

    private static readonly Dictionary<string, string> s_names = new() { ["vllm"] = "app1" };

    private readonly FakeSpeechModel _model = new();
    private readonly FakeServerManager _manager;
    private readonly SpeechHost _host;
    private int _starts;

    public SpeechHostTests()
    {
        _manager = new FakeServerManager(_model);
        _host = new SpeechHost(_model, new FakeLanguageModel(), _manager, TimeProvider.System);
    }

    private Task<SpeechEndpoint> EnsureAsync(SpeechServers servers, SpeechKind kind) =>
        _host.EnsureAsync(servers, kind, () => _starts++, TestContext.Current.CancellationToken);

    [Fact]
    public async Task The_server_starts_once_and_the_other_model_takes_its_place()
    {
        SpeechEndpoint design = await EnsureAsync(s_managed, SpeechKind.Design);
        await EnsureAsync(s_managed, SpeechKind.Design);
        Assert.Equal(new SpeechEndpoint("http://127.0.0.1:8880", FakeServerManager.DesignModel), design);
        Assert.Equal((1, 1), (_starts, _manager.Looks));

        SpeechEndpoint clone = await EnsureAsync(s_managed, SpeechKind.Clone);

        Assert.Equal(new SpeechEndpoint("http://127.0.0.1:8881", FakeServerManager.CloneModel), clone);
        Assert.Equal(["start Voices", "start Lines"], _manager.Commands);
        await _host.StopAsync();
        Assert.Equal("stop Lines", _manager.Commands[^1]);
        Assert.Equal(3, _manager.Commands.Count);
    }

    [Fact]
    public async Task A_server_that_stopped_since_the_last_job_starts_again()
    {
        await EnsureAsync(s_managed, SpeechKind.Design);
        await _manager.StopAsync(FakeServerManager.Design, TestContext.Current.CancellationToken);

        await EnsureAsync(s_managed, SpeechKind.Design);

        Assert.Equal(["start Voices", "stop Voices", "start Voices"], _manager.Commands);
    }

    [Fact]
    public async Task A_server_that_does_not_start_gives_its_reason()
    {
        _manager.StartError = new DataException("Voices did not start: no memory.", innerException: null);

        DataException error = await Assert.ThrowsAsync<DataException>(() => EnsureAsync(s_managed, SpeechKind.Design));

        Assert.Contains("no memory", error.Message, StringComparison.Ordinal);
        Assert.False(_host.IsRunning);
        Assert.True(_host.MustLeave);
        await _host.LeaveAsync();
        Assert.False(_manager.HasIcon);
    }

    [Fact]
    public async Task One_server_can_be_hosted_while_the_app_controls_the_other_one()
    {
        _model.Models[Hosted] = "my/Base";
        var hosted = new SpeechServer { IsManaged = false, Address = Hosted, KeyNames = s_names };
        var servers = new SpeechServers(new SpeechServer(), hosted);

        await EnsureAsync(servers, SpeechKind.Design);
        SpeechEndpoint clone = await EnsureAsync(servers, SpeechKind.Clone);

        Assert.Equal(new SpeechEndpoint(Hosted, "my/Base") { KeyName = "app1" }, clone);
        Assert.Equal(["start Voices"], _manager.Commands);
    }

    [Fact]
    public async Task A_hosted_server_needs_no_server_manager()
    {
        var hosted = new SpeechServer { IsManaged = false, Address = Hosted };
        var servers = new SpeechServers(hosted, hosted);
        DataException error = await Assert.ThrowsAsync<DataException>(() => EnsureAsync(servers, SpeechKind.Clone));
        Assert.Contains("does not answer", error.Message, StringComparison.Ordinal);

        _model.Models[Hosted] = "gemma";
        error = await Assert.ThrowsAsync<DataException>(() => EnsureAsync(servers, SpeechKind.Clone));

        Assert.Contains("the model gemma, and this needs Base", error.Message, StringComparison.Ordinal);
        Assert.Equal(0, _manager.Looks);
    }

    [Theory]
    [InlineData("openrouter", "qwen/qwen-audio-3.1-tts-next", SpeechKind.Design)]
    [InlineData("openrouter", "qwen/qwen-audio-3.1-tts-next", SpeechKind.Clone)]
    [InlineData("vllm", "my/Base", SpeechKind.Clone)]
    public async Task A_model_of_a_provider_is_used_as_the_user_chose_it(string provider, string model, SpeechKind kind)
    {
        var server = new SpeechServer { IsManaged = provider != "vllm", Provider = provider, Model = model, Address = Hosted, KeyNames = s_names };

        SpeechEndpoint endpoint = await EnsureAsync(new SpeechServers(server, server), kind);

        Assert.Equal(new SpeechEndpoint(Hosted, model) { Provider = provider, KeyName = provider == "vllm" ? "app1" : "" }, endpoint);
        Assert.Equal((0, 0), (_starts, _manager.Looks));
        Assert.False(_host.MustLeave);
    }

    [Theory]
    [InlineData("openrouter", "", "no speech model of openrouter")]
    [InlineData("openrouter", "elevenlabs/eleven-v4", "cannot make a voice from a description")]
    [InlineData("vllm", "my/Base", "cannot make a voice from a description")]
    [InlineData("kokoro", "", "no speech model of kokoro")]
    [InlineData("kokoro", "VoiceDesign", "of kokoro cannot make")]
    public async Task A_model_of_a_provider_that_cannot_do_the_job_is_refused(string provider, string model, string message)
    {
        var server = new SpeechServer { IsManaged = provider != "vllm", Provider = provider, Model = model };
        var servers = new SpeechServers(server, server);

        DataException error = await Assert.ThrowsAsync<DataException>(() => EnsureAsync(servers, SpeechKind.Design));

        Assert.Contains(message, error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Gone", "no server with the name Gone")]
    [InlineData(FakeServerManager.Clone, "this needs VoiceDesign")]
    public async Task A_chosen_server_that_cannot_do_the_job_is_refused(string name, string message)
    {
        SpeechServers servers = s_managed with { DesignServer = new SpeechServer { Name = name } };

        DataException error = await Assert.ThrowsAsync<DataException>(() => EnsureAsync(servers, SpeechKind.Design));

        Assert.Contains(message, error.Message, StringComparison.Ordinal);
        Assert.Empty(_manager.Commands);
    }

    [Fact]
    public async Task Without_a_name_a_server_that_runs_comes_before_the_first_one()
    {
        _manager.Servers.Add(new ListedServer("Second", "http://127.0.0.1:8882", FakeServerManager.DesignModel, IsRunning: false));
        _manager.Run("Second");

        SpeechEndpoint design = await EnsureAsync(s_managed, SpeechKind.Design);

        Assert.Equal("http://127.0.0.1:8882", design.Address);
        Assert.Empty(_manager.Commands);
    }

    [Fact]
    public async Task An_empty_list_says_which_model_is_missing()
    {
        _manager.Servers.Clear();

        DataException error = await Assert.ThrowsAsync<DataException>(() => EnsureAsync(s_managed, SpeechKind.Clone));

        Assert.Contains("the model Base", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Stop_leaves_a_server_and_an_icon_that_the_user_started()
    {
        _manager.HasIcon = true;
        _manager.Run(FakeServerManager.Design);
        await EnsureAsync(s_managed, SpeechKind.Design);

        await _host.StopAsync();
        Assert.Empty(_manager.Commands);

        await EnsureAsync(s_managed, SpeechKind.Clone);
        await _host.StopAsync();

        Assert.Equal(["start Lines", "stop Lines"], _manager.Commands);
        Assert.True(_manager.HasIcon);
        Assert.False(_host.MustLeave);
    }

    [Fact]
    public async Task A_cancel_stops_the_wait_and_the_next_job_waits_for_the_same_start()
    {
        var gate = new TaskCompletionSource();
        _manager.StartGate = gate.Task;
        using var cancel = new CancellationTokenSource();
        Task<SpeechEndpoint> first = _host.EnsureAsync(s_managed, SpeechKind.Design, () => _starts++, cancel.Token);
        await cancel.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => first);
        Assert.True(_host.IsRunning);

        Task<SpeechEndpoint> second = EnsureAsync(s_managed, SpeechKind.Design);
        gate.SetResult();
        await second;

        Assert.Equal(["start Voices"], _manager.Commands);
        Assert.True(_host.IsRunning);
    }

    [Fact]
    public async Task The_end_of_the_app_does_not_wait_for_a_stop_that_is_stuck()
    {
        var host = new SpeechHost(_model, new FakeLanguageModel(), _manager, new FastTime());
        await host.EnsureAsync(s_managed, SpeechKind.Clone, () => _starts++, TestContext.Current.CancellationToken);
        _manager.StopGate = new TaskCompletionSource().Task;

        await Assert.ThrowsAsync<TimeoutException>(host.LeaveAsync);
    }

    [Fact]
    public void Only_one_job_uses_the_server_at_a_time()
    {
        using (_host.Reserve())
        {
            Assert.Throws<DataException>(_host.Reserve);
        }

        _host.Reserve().Dispose();
    }
}
