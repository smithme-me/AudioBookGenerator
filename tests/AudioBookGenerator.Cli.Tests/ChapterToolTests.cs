using AudioBookGenerator.Data;
using AudioBookGenerator.Tests;

namespace AudioBookGenerator.Cli.Tests;

public sealed class ChapterToolTests : IDisposable
{
    private readonly FakeProjectStore _store = new();
    private readonly FakeBookReader _reader = new();
    private readonly StringWriter _output = new();
    private readonly StringWriter _errors = new();
    private string? _library;

    public ChapterToolTests() => _reader.Source = new SourceText("Stone Lantern", SampleBook.Text);

    public void Dispose()
    {
        _output.Dispose();
        _errors.Dispose();
    }

    private Task<int> RunAsync(params string[] args)
    {
        var tool = new ChapterTool(Open, "default-library", _output, _errors);
        return tool.RunAsync(args, TestContext.Current.CancellationToken);
    }

    private DataClients Open(string library)
    {
        _library = library;
        var speech = new FakeSpeechModel();
        return new DataClients(
            _store, new FakeAudioStore(), _reader, new FakeRecordingReader(), new FakeLanguageModel(), speech, new FakeServerManager(speech));
    }

    [Fact]
    public async Task A_file_alone_shows_the_chapters_and_writes_nothing()
    {
        Assert.Equal(0, await RunAsync("book.txt"));

        Assert.Contains("Chapter 2", _output.ToString(), StringComparison.Ordinal);
        Assert.Contains("2 chapters", _output.ToString(), StringComparison.Ordinal);
        Assert.Empty(_store.GetProjects());
    }

    [Fact]
    public async Task A_project_gets_the_chapters_under_the_chosen_title()
    {
        Assert.Equal(0, await RunAsync("book.txt", "--project", "The Lanterns", "--title", "01 - Stone Lantern"));

        Book book = Assert.Single(_store.GetBooks("The Lanterns"));
        Assert.Equal("01 - Stone Lantern", book.Title);
        Assert.Equal(2, (await _store.ReadChaptersAsync("The Lanterns", book, TestContext.Current.CancellationToken)).Count);
    }

    [Fact]
    public async Task The_next_book_goes_into_the_project_that_exists()
    {
        _store.CreateProject("The Lanterns");

        Assert.Equal(0, await RunAsync("book.txt", "--project", "the lanterns"));

        Assert.Equal(["The Lanterns"], _store.GetProjects());
        Assert.Single(_store.GetBooks("The Lanterns"));
    }

    [Fact]
    public async Task The_library_option_replaces_the_library_of_the_app()
    {
        await RunAsync("book.txt");
        Assert.Equal(Path.GetFullPath("default-library"), _library);

        await RunAsync("book.txt", "--library", "other");
        Assert.Equal(Path.GetFullPath("other"), _library);
    }

    [Theory]
    [InlineData]
    [InlineData("--project", "The Lanterns")]
    [InlineData("book.txt", "--project")]
    [InlineData("book.txt", "--output", "x")]
    [InlineData("--help")]
    public async Task Wrong_arguments_show_the_usage(params string[] args)
    {
        Assert.Equal(2, await RunAsync(args));

        Assert.Contains("AudioBookGenerator.CLI <file>", _errors.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_failure_gives_its_message_and_code_1()
    {
        _reader.Error = new DataException("The file is damaged.", innerException: null);

        Assert.Equal(1, await RunAsync("book.txt"));

        Assert.Equal("The file is damaged.", _errors.ToString().Trim());
    }

    [Fact]
    public async Task A_book_that_the_project_has_stays_as_it_is()
    {
        Assert.Equal(0, await RunAsync("book.txt", "--project", "The Lanterns"));

        Assert.Equal(1, await RunAsync("book.txt", "--project", "The Lanterns"));
    }
}
