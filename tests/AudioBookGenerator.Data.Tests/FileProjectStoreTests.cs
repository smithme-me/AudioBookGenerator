using AudioBookGenerator.Data.Library;

namespace AudioBookGenerator.Data.Tests;

public sealed class FileProjectStoreTests : IDisposable
{
    private const string Project = "The Lanterns";

    private readonly TemporaryFolder _folder = new();
    private readonly FileProjectStore _store;

    public FileProjectStoreTests()
    {
        _store = new FileProjectStore(new Folders(() => _folder.FullPath));
        _store.CreateProject(Project);
    }

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public void Dispose() => _folder.Dispose();

    private static ChapterRef Chapter(string title) => new("Stone Lantern", title);

    private static Character Malin() => Character.Named("Malin") with
    {
        Aliases = ["Scout Malin"],
        Voice = new VoiceTraits { Age = 29, Levels = new Dictionary<VoiceQuality, int> { [VoiceQuality.Pitch] = 1 } },
        Fields = new Dictionary<CharacterField, string> { [CharacterField.Hair] = "black, “short”" },
        Facts = [new Fact(CharacterField.Hair, "black", "her black hair", Chapter("Chapter 1"))],
        Personas = [new Persona("Herald", new Dictionary<CharacterField, string> { [CharacterField.Eyes] = "white" }, [Chapter("Chapter 2")])],
        Chapters = [Chapter("Chapter 1"), Chapter("Chapter 2")],
        Narrations = [new Narration(Chapter("Chapter 1"), "Herald"), new Narration(Chapter("Chapter 2"), Persona: null)],
        Voices =
        [
            new VoiceTake("t1", "Herald", "cold", "Hello.", IsUsed: true)
            {
                Seed = 42,
                Settings = new VoiceSettings { Pace = 85 },
                HasPreview = true,
            },
        ],
        Scenes = [new Scene(Chapter("Chapter 1"), "She flies.", ["Joel"], IsEdited: true)],
        IsEdited = true,
    };

    [Fact]
    public void A_character_has_a_folder_with_a_profile()
    {
        Character saved = _store.SaveCharacter(Project, Malin());

        Assert.Equal("Malin", saved.Id);
        string json = File.ReadAllText(_folder.PathOf(Project, "Characters", "Malin", "profile.json"));
        Assert.Contains("\"Hair\": \"black, “short”", json.Replace("\\\"", "", StringComparison.Ordinal), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void A_saved_character_loads_again()
    {
        _store.SaveCharacter(Project, Malin());

        Character loaded = Assert.Single(_store.GetCharacters(Project));

        Assert.Equal("Malin", loaded.Name);
        Assert.Equal(["Scout Malin"], loaded.Aliases);
        Assert.Equal("black, “short”", loaded.Get(CharacterField.Hair));
        Assert.Equal((29, 1), (loaded.Voice?.Age, loaded.Voice?.Levels[VoiceQuality.Pitch]));
        Assert.Equal(Malin().Facts, loaded.Facts);
        Assert.Equal(Malin().Chapters, loaded.Chapters);
        Assert.Equal(Malin().Voices, loaded.Voices);
        Assert.Equal(Malin().Narrations, loaded.Narrations);
        Assert.Equal(("She flies.", true), (Assert.Single(loaded.Scenes).Text, loaded.Scenes[0].IsEdited));
        Persona herald = Assert.Single(loaded.Personas);
        Assert.Equal(("Herald", "white"), (herald.Name, herald.Fields[CharacterField.Eyes]));
        Assert.Equal([Chapter("Chapter 2")], herald.Chapters);
        Assert.True(loaded.IsEdited);
    }

    [Fact]
    public void A_new_name_moves_the_folder_with_the_other_files_in_it()
    {
        Character saved = _store.SaveCharacter(Project, Malin());
        File.WriteAllText(_folder.PathOf(Project, "Characters", "Malin", "portrait.png"), "picture");

        Character renamed = _store.SaveCharacter(Project, saved with { Name = "Malin of Fenby" });

        Assert.Equal("Malin of Fenby", renamed.Id);
        Assert.False(Directory.Exists(_folder.PathOf(Project, "Characters", "Malin")));
        Assert.True(File.Exists(_folder.PathOf(Project, "Characters", "Malin of Fenby", "portrait.png")));
        Assert.Single(_store.GetCharacters(Project));
    }

    [Fact]
    public void Two_characters_with_one_name_get_two_folders_and_keep_them()
    {
        _store.SaveCharacter(Project, Malin());
        Character second = _store.SaveCharacter(Project, Malin());

        Character again = _store.SaveCharacter(Project, second);

        Assert.Equal("Malin (2)", again.Id);
        Assert.Equal(2, _store.GetCharacters(Project).Count);
    }

    [Fact]
    public void A_folder_without_a_profile_is_not_a_character()
    {
        Directory.CreateDirectory(_folder.PathOf(Project, "Characters", "Ideas"));

        Assert.Empty(_store.GetCharacters(Project));
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("{ not json")]
    [InlineData("{ \"name\": null }")]
    [InlineData("{ \"id\": \"x\", \"name\": \"x\", \"aliases\": [], \"fields\": { \"NoSuchField\": \"x\" }, \"facts\": [], \"isEdited\": false }")]
    public void A_damaged_profile_gives_a_message_with_its_path(string json)
    {
        Directory.CreateDirectory(_folder.PathOf(Project, "Characters", "Malin"));
        string file = _folder.PathOf(Project, "Characters", "Malin", "profile.json");
        File.WriteAllText(file, json);

        DataException ex = Assert.Throws<DataException>(() => _store.GetCharacters(Project));

        Assert.Contains(file, ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_project_name_is_used_once()
    {
        Assert.Throws<DataException>(() => _store.CreateProject("The Lanterns"));
        Assert.Equal([Project], _store.GetProjects());
    }

    [Fact]
    public void A_library_that_does_not_exist_has_no_projects() =>
        Assert.Empty(new FileProjectStore(new Folders(() => _folder.PathOf("missing"))).GetProjects());

    [Fact]
    public async Task A_book_becomes_a_numbered_file_for_each_chapter()
    {
        ChapterText[] chapters = [new("PART ONE: EMBERS", "One."), new("Chapter 2", "Two.\n\nThree.")];

        Book book = await _store.AddBookAsync(Project, "01 - Stone Lantern", chapters, Token);

        string folder = _folder.PathOf(Project, "Books", "01 - Stone Lantern");
        Assert.Equal(["01 - PART ONE EMBERS.txt", "02 - Chapter 2.txt"], Directory.GetFiles(folder).Select(Path.GetFileName).Order());
        IReadOnlyList<ChapterText> read = await _store.ReadChaptersAsync(Project, book, Token);
        Assert.Equal([new ChapterText("PART ONE EMBERS", "One."), new ChapterText("Chapter 2", "Two.\n\nThree.")], read);
    }

    [Fact]
    public async Task More_than_99_chapters_stay_in_their_order()
    {
        ChapterText[] chapters = [.. Enumerable.Range(1, 120).Select(i => new ChapterText($"Chapter {i}", $"{i}"))];

        Book book = await _store.AddBookAsync(Project, "Long", chapters, Token);

        Assert.Equal(chapters, await _store.ReadChaptersAsync(Project, book, Token));
    }

    [Fact]
    public async Task A_book_is_never_replaced()
    {
        Book book = await _store.AddBookAsync(Project, "Stone Lantern", [new("Chapter 1", "Corrected by hand.")], Token);

        await Assert.ThrowsAsync<DataException>(() => _store.AddBookAsync(Project, "Stone Lantern", [new("Chapter 1", "New.")], Token));

        ChapterText chapter = Assert.Single(await _store.ReadChaptersAsync(Project, book, Token));
        Assert.Equal("Corrected by hand.", chapter.Text);
    }

    [Fact]
    public async Task A_file_that_the_user_adds_is_a_chapter()
    {
        Book book = await _store.AddBookAsync(Project, "Notes", [new("Chapter 1", "One.")], Token);
        await File.WriteAllTextAsync(_folder.PathOf(Project, "Books", "Notes", "Extra.txt"), "a\r\n\r\nb", Token);

        IReadOnlyList<ChapterText> chapters = await _store.ReadChaptersAsync(Project, book, Token);

        Assert.Equal(new ChapterText("Extra", "a\n\nb"), chapters[1]);
    }

    [Fact]
    public async Task The_cast_of_a_book_loads_again_and_is_not_a_chapter()
    {
        Book book = await _store.AddBookAsync(Project, "Stone Lantern", [new("Chapter 1", "One.")], Token);
        Assert.Null(_store.GetCast(Project, book));

        _store.SaveCast(Project, book, new BookCast("id", [new CastName("Flint", ["Flint"], ["Falcon"], IsAnimal: true, 53)]));

        BookCast? cast = _store.GetCast(Project, book);
        Assert.Equal("id", cast?.TextId);
        Assert.Equal(["Falcon"], Assert.Single(cast?.Characters ?? []).Titles);
        Assert.Equal(["Chapter 1"], _store.GetChapterTitles(Project, book));
    }

    [Fact]
    public async Task Notes_load_again_and_an_unread_passage_has_none()
    {
        Book book = await _store.AddBookAsync(Project, "Stone Lantern", [new("Chapter 1", "One.")], Token);

        _store.SaveNotes(Project, book, "abc", new PassageNotes([new Sighting("Malin", [], Chapter("Chapter 1"), Malin().Facts)]));

        PassageNotes? notes = _store.GetNotes(Project, book, "abc");
        Assert.Equal("Malin", notes?.Sightings.Single().Name);
        Assert.Null(_store.GetNotes(Project, book, "def"));
        Assert.Single(await _store.ReadChaptersAsync(Project, book, Token));
    }

    [Fact]
    public void Events_load_again()
    {
        Assert.Empty(_store.GetTimeline(Project).Events);
        var place = new EventPlace(Chapter("Chapter 1"), IsBefore: true);
        var fight = new StoryEvent("They fight.", ["Malin", "Joel"], Chapter: null) { Place = place };

        _store.SaveTimeline(Project, new StoryTimeline { Events = [fight] });

        StoryEvent loaded = Assert.Single(_store.GetTimeline(Project).Events);
        Assert.Equal((fight.Text, place, null), (loaded.Text, loaded.Place, loaded.Chapter));
        Assert.Equal(fight.Characters, loaded.Characters);
    }

    [Fact]
    public void A_timeline_of_an_older_version_loads_without_its_times()
    {
        Write("""
            {
              "moments": [{ "name": "x", "quotes": ["q"], "chapters": [{ "book": "Stone Lantern", "chapter": "Chapter 1" }] }], "isEdited": true,
              "events": [{ "text": "a", "characters": ["Joel"], "chapter": null, "moment": "x" }]
            }
            """, "timeline.json");

        StoryEvent loaded = Assert.Single(_store.GetTimeline(Project).Events);
        Assert.Equal(("a", null, null), (loaded.Text, loaded.Chapter, loaded.Place));
    }

    [Fact]
    public void A_voice_setting_that_the_file_does_not_have_gets_the_standard_value()
    {
        Write("""
            {
              "id": "Malin", "name": "Malin", "aliases": [], "fields": {}, "facts": [],
              "personas": [], "chapters": [], "isEdited": false,
              "voices": [{ "id": "t1", "persona": null, "description": "low", "text": "Hello.", "isUsed": true, "settings": { "pace": 90 } }]
            }
            """, "Characters", "Malin", "profile.json");

        Assert.Equal(new VoiceSettings { Pace = 90 }, Assert.Single(Assert.Single(_store.GetCharacters(Project)).Voices).Settings);
    }

    [Fact]
    public async Task Files_of_an_older_version_load_without_scenes_events_and_seeds()
    {
        Book book = await _store.AddBookAsync(Project, "Stone Lantern", [new("Chapter 1", "One.")], Token);
        Write("""
            {
              "id": "Malin", "name": "Malin", "aliases": [], "fields": {}, "facts": [],
              "personas": [], "chapters": [], "isEdited": false,
              "voices": [{ "id": "t1", "persona": null, "description": "low", "text": "Hello.", "isUsed": true }]
            }
            """, "Characters", "Malin", "profile.json");
        Write("""{ "moments": [], "isEdited": false }""", "timeline.json");
        Write("""
            {
              "sightings": [{ "name": "Malin", "aliases": [], "chapter": { "book": "Stone Lantern", "chapter": "Chapter 1" }, "facts": [] }],
              "times": [{ "time": "x", "isFlashback": false, "quote": "q", "chapter": { "book": "Stone Lantern", "chapter": "Chapter 1" } }]
            }
            """, "Books", "Stone Lantern", "Analysis", "abc.json");

        Character malin = Assert.Single(_store.GetCharacters(Project));
        Assert.Empty(malin.Scenes);
        Assert.Empty(malin.Narrations);
        Assert.Null(Assert.Single(malin.Voices).Seed);
        Assert.Null(Assert.Single(malin.Voices).Settings);
        Assert.Empty(_store.GetTimeline(Project).Events);
        Assert.Null(Assert.Single(_store.GetNotes(Project, book, "abc")?.Sightings ?? []).Scene);

        _store.SaveCharacter(Project, malin);
        _store.SaveTimeline(Project, _store.GetTimeline(Project));
        Assert.Empty(Assert.Single(_store.GetCharacters(Project)).Scenes);
    }

    [Theory]
    [InlineData("")]
    [InlineData("[]")]
    [InlineData("""{ "events": [{ "text": null, "characters": ["Joel"], "chapter": null }] }""")]
    public void A_damaged_timeline_gives_a_message_with_its_path(string json)
    {
        Write(json, "timeline.json");

        DataException ex = Assert.Throws<DataException>(() => _store.GetTimeline(Project));

        Assert.Contains("timeline.json", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Rephrases_load_again_in_their_order()
    {
        Assert.Empty(_store.GetRephrases(Project));
        Rephrase[] rephrases = [new("Tynes", "Tines"), new("d\u2019Arc", "dark")];

        _store.SaveRephrases(Project, rephrases);

        Assert.Equal(rephrases, _store.GetRephrases(Project));
    }

    [Fact]
    public void An_empty_place_in_the_rephrases_is_skipped()
    {
        Write("""[null, { "text": "Tynes", "spoken": "Tines" }]""", "rephrases.json");

        Assert.Equal([new Rephrase("Tynes", "Tines")], _store.GetRephrases(Project));
    }

    [Theory]
    [InlineData("")]
    [InlineData("{}")]
    [InlineData("""[{ "text": "Tynes" }]""")]
    [InlineData("""[{ "text": null, "spoken": "Tines" }]""")]
    public void Damaged_rephrases_give_a_message_with_their_path(string json)
    {
        Write(json, "rephrases.json");

        DataException ex = Assert.Throws<DataException>(() => _store.GetRephrases(Project));

        Assert.Contains("rephrases.json", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void A_profile_of_an_older_version_keeps_what_it_says_about_relationships()
    {
        Write("""
            {
              "id": "Malin", "name": "Malin", "aliases": [], "fields": { "Relationships": "Wife of Joel" },
              "facts": [{ "field": "Relationships", "value": "wife", "quote": "his wife", "chapter": { "book": "Stone Lantern", "chapter": "1" } }],
              "personas": [], "chapters": [], "isEdited": false, "voices": []
            }
            """, "Characters", "Malin", "profile.json");

        _store.SaveCharacter(Project, Assert.Single(_store.GetCharacters(Project)));

        Character malin = Assert.Single(_store.GetCharacters(Project));
        Assert.Equal("Wife of Joel", malin.Get(CharacterField.Relationships));
        Assert.Equal(CharacterField.Relationships, Assert.Single(malin.Facts).Field);
    }

    private void Write(string json, params string[] path)
    {
        string file = _folder.PathOf([Project, .. path]);
        Directory.CreateDirectory(Path.GetDirectoryName(file) ?? "");
        File.WriteAllText(file, json);
    }

    [Fact]
    public async Task Each_chapter_has_its_own_title_also_in_a_book_with_parts()
    {
        Book book = await _store.AddBookAsync(Project, "Parts", [new("Chapter 1", "a"), new("Chapter 1", "b"), new("Chapter 1", "c")], Token);

        Assert.Equal(["Chapter 1", "Chapter 1 (2)", "Chapter 1 (3)"], _store.GetChapterTitles(Project, book));
        IReadOnlyList<ChapterText> chapters = await _store.ReadChaptersAsync(Project, book, Token);
        Assert.Equal(_store.GetChapterTitles(Project, book), chapters.Select(c => c.Title));
    }

    [Fact]
    public async Task A_book_and_its_chapters_know_their_place_on_the_disk()
    {
        Book book = await _store.AddBookAsync(Project, "Stone Lantern", [new("Chapter 1", "a"), new("Chapter 1", "b")], Token);

        Assert.Equal(_folder.PathOf(Project, "Books", "Stone Lantern"), _store.FolderOfBook(Project, book));
        Assert.Equal("b", await File.ReadAllTextAsync(_store.FileOfChapter(Project, Chapter("Chapter 1 (2)")), Token));
    }

    [Fact]
    public async Task A_book_or_a_chapter_that_the_user_moved_away_gives_a_message()
    {
        Book book = await _store.AddBookAsync(Project, "Stone Lantern", [new("Chapter 1", "a")], Token);
        File.Delete(_store.FileOfChapter(Project, Chapter("Chapter 1")));
        Assert.Throws<DataException>(() => _store.FileOfChapter(Project, Chapter("Chapter 1")));

        Directory.Delete(_store.FolderOfBook(Project, book), recursive: true);

        Assert.Throws<DataException>(() => _store.FileOfChapter(Project, Chapter("Chapter 1")));
        Assert.Throws<DataException>(() => _store.FolderOfBook(Project, book));
    }

    [Theory]
    [InlineData("..")]
    [InlineData("../../Outside")]
    [InlineData("")]
    public void The_place_of_a_book_is_never_outside_the_library(string title)
    {
        Assert.Throws<DataException>(() => _store.FolderOfBook(Project, new Book(title)));
        Assert.Throws<DataException>(() => _store.FileOfChapter(Project, new ChapterRef(title, "Chapter 1")));
    }

    [Fact]
    public void A_deleted_character_is_gone_and_the_others_stay()
    {
        Character malin = _store.SaveCharacter(Project, Malin());
        _store.SaveCharacter(Project, Malin() with { Name = "Joel" });

        _store.DeleteCharacter(Project, malin.Id);

        Assert.Equal("Joel", Assert.Single(_store.GetCharacters(Project)).Name);
    }

    /// <summary>OneDrive marks each folder that it syncs as read-only.</summary>
    [Fact]
    public async Task A_project_with_read_only_folders_and_files_can_be_deleted()
    {
        Book book = await _store.AddBookAsync(Project, "Stone Lantern", [new("Chapter 1", "One.")], Token);
        _store.SaveNotes(Project, book, "abc", new PassageNotes([]));
        _store.SaveCharacter(Project, Malin());
        var project = new DirectoryInfo(_folder.PathOf(Project));
        foreach (FileSystemInfo item in project.EnumerateFileSystemInfos("*", SearchOption.AllDirectories).Append(project))
        {
            item.Attributes |= FileAttributes.ReadOnly;
        }

        _store.DeleteProject(Project);

        Assert.False(Directory.Exists(project.FullName));
    }

    [Fact]
    public void A_deleted_project_leaves_the_folder_that_a_link_in_it_points_to()
    {
        DirectoryInfo outside = Directory.CreateDirectory(_folder.PathOf("Outside"));
        string file = Path.Combine(outside.FullName, "keep.txt");
        File.WriteAllText(file, "x");
        File.SetAttributes(file, FileAttributes.ReadOnly);
        try
        {
            Directory.CreateSymbolicLink(_folder.PathOf(Project, "Link"), outside.FullName);
        }
        catch (IOException)
        {
            File.SetAttributes(file, FileAttributes.Normal);
            Assert.Skip("Windows lets this user make no links.");
        }

        _store.DeleteProject(Project);

        Assert.False(Directory.Exists(_folder.PathOf(Project)));
        Assert.True(File.GetAttributes(file).HasFlag(FileAttributes.ReadOnly));
        File.SetAttributes(file, FileAttributes.Normal);
    }
}
