using AudioBookGenerator.Data.Library;

namespace AudioBookGenerator.Data.Tests;

public sealed class FileAudioStoreTests : IAsyncLifetime
{
    private const string Project = "The Lanterns";

    private static readonly ChapterRef s_first = new("Stone Lantern", "Chapter 1");

    private readonly TemporaryFolder _folder = new();
    private readonly FileProjectStore _projects;
    private readonly FileAudioStore _store;

    public FileAudioStoreTests()
    {
        var folders = new Folders(() => _folder.PathOf("library"));
        _projects = new FileProjectStore(folders);
        _store = new FileAudioStore(folders, _folder.PathOf("lines"));
    }

    private string AudioFolder => _folder.PathOf("library", Project, "Books", "Stone Lantern", "Audio");

    public async ValueTask InitializeAsync()
    {
        _projects.CreateProject(Project);
        await _projects.AddBookAsync(Project, "Stone Lantern", [new("Chapter 1", "a"), new("Chapter 1", "b")], CancellationToken.None);
    }

    public ValueTask DisposeAsync()
    {
        _folder.Dispose();
        return ValueTask.CompletedTask;
    }

    [Fact]
    public void A_sample_is_beside_the_profile_and_moves_with_a_new_name()
    {
        Character malin = _projects.SaveCharacter(Project, Character.Named("Malin"));
        _store.SaveTake(Project, malin.Id, "t1", [1, 2]);

        Character renamed = _projects.SaveCharacter(Project, malin with { Name = "Herald Malin" });

        Assert.Equal([1, 2], _store.ReadTake(Project, renamed.Id, "t1"));
        Assert.True(File.Exists(_folder.PathOf("library", Project, "Characters", "Herald Malin", "Voices", "t1.wav")));
        _store.DeleteTake(Project, renamed.Id, "t1");
        Assert.Throws<DataException>(() => _store.ReadTake(Project, renamed.Id, "t1"));
    }

    [Fact]
    public void A_script_loads_again_with_the_name_of_its_chapter_file()
    {
        Assert.Null(_store.GetScript(Project, s_first));

        _store.SaveScript(Project, s_first, new ChapterScript("id", [new ScriptLine("Hello.", "Malin", "Scout", EndsParagraph: true)]));

        ChapterScript? script = _store.GetScript(Project, s_first);
        Assert.Equal("id", script?.TextId);
        Assert.Equal([new ScriptLine("Hello.", "Malin", "Scout", EndsParagraph: true)], script?.Lines);
        Assert.True(File.Exists(_folder.PathOf("library", Project, "Books", "Stone Lantern", "Scripts", "01 - Chapter 1.json")));
    }

    [Fact]
    public void The_lines_of_a_chapter_stay_until_it_is_made_without_them()
    {
        ChapterRef second = s_first with { Chapter = "Chapter 1 (2)" };
        _store.SaveLine(Project, s_first, "a", [1]);
        _store.SaveLine(Project, s_first, "b", [2]);
        _store.SaveLine(Project, second, "c", [3]);

        _store.DeleteOtherLines(Project, s_first, new HashSet<string> { "b" });

        Assert.Null(_store.GetLine(Project, s_first, "a"));
        Assert.Equal([2], _store.GetLine(Project, s_first, "b"));
        Assert.Equal([3], _store.GetLine(Project, second, "c"));

        _store.DeleteLines(Project, new Book("Stone Lantern"));
        Assert.Null(_store.GetLine(Project, second, "c"));
        _store.DeleteLines(Project, book: null);
    }

    [Fact]
    public void The_wav_file_is_the_audio_until_the_mp3_file_is_complete()
    {
        Assert.Null(_store.FindAudio(Project, s_first));
        string wav = _store.SaveAudio(Project, s_first, [1]);
        string mp3 = _store.AudioFile(Project, s_first, "mp3");
        Assert.Equal(Path.Combine(AudioFolder, "01 - Chapter 1.mp3"), mp3);

        File.WriteAllBytes(mp3, [2]);
        Assert.Equal(wav, _store.FindAudio(Project, s_first));
        _store.DeleteWav(Project, s_first);

        Assert.Equal(mp3, _store.FindAudio(Project, s_first));
        Assert.False(File.Exists(wav));
        _store.SaveAudio(Project, s_first, [3]);
        Assert.Equal(wav, _store.FindAudio(Project, s_first));
    }

    [Fact]
    public void Without_an_mp3_file_the_wav_file_is_never_deleted()
    {
        string wav = _store.SaveAudio(Project, s_first, [1]);

        _store.DeleteWav(Project, s_first);

        Assert.Equal(wav, _store.FindAudio(Project, s_first));
    }

    [Fact]
    public void A_chapter_without_a_file_gives_a_message() =>
        Assert.Throws<DataException>(() => _store.SaveAudio(Project, s_first with { Chapter = "Chapter 9" }, [1]));
}
