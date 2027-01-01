using AudioBookGenerator.Data.Servers;
using AudioBookGenerator.Data.Tools;
using AudioBookGenerator.Platform;
using AudioBookGenerator.Tests;

namespace AudioBookGenerator.Data.Tests;

public sealed class ServerManagerTests
{
    private readonly FakePrograms _programs = new();
    private readonly ServerManager _manager;

    public ServerManagerTests() =>
        _manager = new ServerManager(new Tool(_programs, ServerManager.Program), new Tool(_programs, ServerManager.AppProgram));

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private void Answer(string output) => _programs.Result = new ProgramResult(0, output, "");

    [Fact]
    public async Task The_list_has_each_server_with_a_name_and_an_address()
    {
        Answer("""
            {"servers":[
              {"name":"Voices","address":"http://127.0.0.1:8880","model":"a/VoiceDesign","state":"running","isManaged":true},
              {"name":"Lines","address":"http://127.0.0.1:8881","model":null,"state":"starting","isManaged":false},
              {"name":null,"address":"x"},
              {"name":"No address"}]}
            """);

        ListedServer[] expected =
        [
            new("Voices", "http://127.0.0.1:8880", "a/VoiceDesign", IsRunning: true),
            new("Lines", "http://127.0.0.1:8881", Model: null, IsRunning: false),
        ];

        Assert.Equal(expected, await _manager.GetServersAsync(Token));
        Assert.Equal(["list", "--json"], Assert.Single(_programs.OwnRuns).Arguments);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""{"servers":null}""")]
    public async Task A_list_without_servers_is_empty(string output)
    {
        Answer(output);

        Assert.Empty(await _manager.GetServersAsync(Token));
    }

    [Fact]
    public async Task A_start_makes_room_and_tells_what_it_changed()
    {
        Answer("""{"name":"Lines","address":"http://127.0.0.1:8881","model":"a/Base","started":true,"stopped":["Voices"]}""");

        ServerStart start = await _manager.StartAsync("Lines", Token);

        Assert.Equal(new SpeechEndpoint("http://127.0.0.1:8881", "a/Base"), start.Endpoint);
        Assert.True(start.IsNew);
        Assert.Equal(["Voices"], start.Stopped);
        Assert.Equal(["start", "Lines", "--only", "--json"], Assert.Single(_programs.OwnRuns).Arguments);
    }

    [Fact]
    public async Task A_failure_gives_the_reason_and_not_the_progress_before_it()
    {
        _programs.Result = new ProgramResult(1, "", "Voices is stopped.\r\nStarting Lines.\r\nLines did not start: no memory");

        DataException error = await Assert.ThrowsAsync<DataException>(() => _manager.StartAsync("Lines", Token));

        Assert.Equal("Lines did not start: no memory", error.Message);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task The_icon_tells_if_it_is_new(bool isNew)
    {
        Answer($$"""{"running":true,"changed":{{(isNew ? "true" : "false")}}}""");

        Assert.Equal(isNew, await _manager.ShowIconAsync(Token));
    }

    [Fact]
    public async Task The_other_commands_have_their_own_words()
    {
        await _manager.StopAsync("Lines", Token);
        await _manager.HideIconAsync(Token);
        await _manager.OpenAsync(Token);

        string[] expected =
        [
            "TTS.ServerManager/TTS.ServerManager.CLI stop Lines",
            "TTS.ServerManager/TTS.ServerManager.CLI tray stop",
            "TTS.ServerManager/TTS.ServerManager ",
        ];

        Assert.Equal(expected, _programs.OwnRuns.Select(r => $"{r.Program} {string.Join(' ', r.Arguments)}"));
    }
}
