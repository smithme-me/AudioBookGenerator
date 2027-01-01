using AudioBookGenerator.Core.Analysis;
using AudioBookGenerator.Core.Characters;
using AudioBookGenerator.Data;
using AudioBookGenerator.Tests;

namespace AudioBookGenerator.Core.Tests;

public sealed class BookAnalysisTests
{
    private const string Project = "The Lanterns";

    private readonly FakeProjectStore _store = new();
    private readonly FakeLanguageModel _model = new();
    private readonly List<AnalysisProgress> _progress = [];

    public BookAnalysisTests() => _store.CreateProject(Project);

    private BookAnalysis Analysis => new(_model, _store, TimeProvider.System);

    private Character Malin => Assert.Single(_store.GetCharacters(Project));

    private void SaveSpeaker(string name, string voice, params ChapterRef[] chapters) =>
        _store.SaveCharacter(Project, SampleBook.Character(name, (CharacterField.VoiceDescription, voice)) with { Chapters = chapters });

    private async Task<AnalysisResult> RunAsync(string title, IReadOnlyList<ChapterText> chapters)
    {
        Book book = _store.GetBooks(Project).FirstOrDefault(b => b.Title == title)
            ?? await _store.AddBookAsync(Project, title, chapters, TestContext.Current.CancellationToken);

        var server = new ModelServer("ollama", "http://localhost", "qwen");
        var request = new AnalysisRequest(Project, [new BookChapters(book, chapters)], Characters: null, server);
        return await Analysis.RunAsync(request, _progress.Add, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task A_run_reads_each_chapter_and_writes_the_profiles()
    {
        AnalysisResult result = await RunAsync("Stone Lantern", SampleBook.Chapters);

        Assert.Equal(["Malin"], result.Written);
        Assert.Equal("short black hair", Malin.Get(CharacterField.Hair));
        Assert.Equal(FakeLanguageModel.VoiceText, Malin.Get(CharacterField.VoiceDescription));
        Assert.Equal(9, Malin.Voice?.Levels.Count);
        Assert.Equal(4, Malin.Facts.Count);
        Assert.False(Malin.IsEdited);
        Assert.Equal(
            [
                new(AnalysisStage.Reading, 1, 2, "Chapter 1"),
                new(AnalysisStage.Reading, 2, 2, "Chapter 2"),
                new(AnalysisStage.Writing, 1, 1, "Malin"),
            ],
            _progress);
    }

    [Fact]
    public async Task A_second_run_asks_nothing_again()
    {
        await RunAsync("Stone Lantern", SampleBook.Chapters);
        _model.Questions.Clear();

        AnalysisResult result = await RunAsync("Stone Lantern", SampleBook.Chapters);

        Assert.Empty(_model.Questions);
        Assert.Empty(result.Written);
    }

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 2)]
    public async Task A_failure_gets_a_second_try_only_when_that_can_help(bool isFinal, int tries)
    {
        _model.Error = new DataException("No.", innerException: null) { IsFinal = isFinal };

        await Assert.ThrowsAsync<DataException>(() => RunAsync("Stone Lantern", [SampleBook.Chapters[0]]));

        Assert.Equal(tries, _model.Questions.Count);
    }

    [Fact]
    public async Task A_run_after_a_stop_continues_with_the_next_chapter()
    {
        _model.Error = new HttpRequestException("The server is off.");
        await Assert.ThrowsAsync<HttpRequestException>(() => RunAsync("Stone Lantern", SampleBook.Chapters));
        _model.Error = null;
        await RunAsync("Stone Lantern", [SampleBook.Chapters[0]]);
        _progress.Clear();

        await RunAsync("Stone Lantern", SampleBook.Chapters);

        Assert.Equal([new(AnalysisStage.Reading, 2, 2, "Chapter 2")], _progress);
    }

    [Fact]
    public async Task A_chapter_is_read_until_its_text_changes()
    {
        ChapterText chapter = SampleBook.Chapters[0];
        await RunAsync("Stone Lantern", [chapter]);
        var book = new Book("Stone Lantern");

        Assert.True(Analysis.IsRead(Project, book, chapter));
        Assert.False(Analysis.IsRead(Project, book, chapter with { Text = "Corrected." }));
        Assert.False(Analysis.IsRead(Project, book, SampleBook.Chapters[1]));
    }

    [Fact]
    public async Task A_character_with_few_facts_is_only_named()
    {
        _model.Answer = _ => """{"characters":[{"name":"Joel","aliases":[],"facts":[]}]}""";

        AnalysisResult result = await RunAsync("Stone Lantern", SampleBook.Chapters);

        Assert.Equal(["Joel"], result.Minor);
        Assert.Empty(_store.GetCharacters(Project));
    }

    [Fact]
    public async Task A_profile_from_before_the_species_is_written_again_and_loses_the_voice_of_a_person()
    {
        await RunAsync("Stone Lantern", SampleBook.Chapters);
        IReadOnlyDictionary<CharacterField, string> fields = Malin.Fields;
        _store.SaveCharacter(Project, Malin with { Fields = fields.Where(f => f.Key != CharacterField.Species).ToDictionary() });
        _model.Answer = _ => """{"fields":{"Species":"Giant falcon","Hair":"feathers"},"voice":{"speaks":"none"}}""";

        AnalysisResult result = await RunAsync("Stone Lantern", SampleBook.Chapters);

        Assert.Equal(["Malin"], result.Written);
        Assert.Equal("Giant falcon", Malin.Get(CharacterField.Species));
        Assert.Equal("", Malin.Get(CharacterField.VoiceDescription));
        Assert.Equal("Scout", Malin.Get(CharacterField.Role));
    }

    [Fact]
    public async Task A_profile_from_before_the_chart_gets_the_parts_of_the_voice_once_and_keeps_the_text_of_the_user()
    {
        await RunAsync("Stone Lantern", SampleBook.Chapters);
        Character old = Personas.SetField(Malin, persona: null, CharacterField.VoiceDescription, "My own words.");
        _store.SaveCharacter(Project, old with { Voice = null, IsEdited = true });

        AnalysisResult result = await RunAsync("Stone Lantern", SampleBook.Chapters);
        AnalysisResult next = await RunAsync("Stone Lantern", SampleBook.Chapters);

        Assert.Equal(["Malin"], result.Written);
        Assert.Empty(next.Written);
        Assert.Equal("My own words.", Malin.Get(CharacterField.VoiceDescription));
        Assert.Equal(3, Malin.Voice?.Levels[VoiceQuality.Speed]);
    }

    [Fact]
    public async Task A_voice_without_a_level_for_each_quality_is_asked_again()
    {
        Func<ModelQuestion, string> good = _model.Answer;
        _model.Answer = q => q.ShapeName == "profile" && _model.Questions.Count(o => o.ShapeName == "profile") == 1
            ? good(q).Replace("\"Nasality\":\"medium\",", "", StringComparison.Ordinal)
            : good(q);

        AnalysisResult result = await RunAsync("Stone Lantern", SampleBook.Chapters);

        Assert.Equal(["Malin"], result.Written);
        Assert.Equal(2, _model.Questions.Count(q => q.ShapeName == "profile"));
    }

    [Fact]
    public async Task The_question_for_a_profile_has_the_voices_of_the_same_chapters_and_not_its_own_old_one()
    {
        ChapterRef here = SampleBook.Chapter("Chapter 1");
        SaveSpeaker("Malin", "An old voice.", here);
        SaveSpeaker("Joel", "A hoarse voice.", here);
        SaveSpeaker("Flint", "", here);
        SaveSpeaker("Philippa", "A shrill voice.", new ChapterRef("Another book", "Chapter 1"));

        await RunAsync("Stone Lantern", SampleBook.Chapters);

        string question = Assert.Single(_model.Questions, q => q.ShapeName == "profile").Text;
        Assert.EndsWith("\nThe voices of other characters:\n- Joel: A hoarse voice.\n", question, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_question_has_only_the_12_voices_with_the_most_shared_chapters()
    {
        ChapterRef first = SampleBook.Chapter("Chapter 1");
        foreach (int number in Enumerable.Range(1, 13))
        {
            SaveSpeaker($"Scout{number}", $"Voice {number}.", number == 13 ? [first, SampleBook.Chapter("Chapter 2")] : [first]);
        }

        await RunAsync("Stone Lantern", [new("Chapter 1", SampleBook.Chapters[0].Text), new("Chapter 2", SampleBook.Chapters[0].Text + " Again.")]);

        string question = Assert.Single(_model.Questions, q => q.ShapeName == "profile").Text;
        string[] voices = [.. question.Split('\n').Where(l => l.StartsWith("- Scout", StringComparison.Ordinal))];
        Assert.Equal(12, voices.Length);
        Assert.Equal("- Scout13: Voice 13.", voices[0]);
    }

    [Fact]
    public async Task One_bad_answer_is_asked_again()
    {
        Func<ModelQuestion, string> good = _model.Answer;
        _model.Answer = q => _model.Questions.Count == 1 ? "no" : good(q);

        AnalysisResult result = await RunAsync("Stone Lantern", SampleBook.Chapters);

        Assert.Equal(0, result.FailedPassages);
        Assert.Equal(["Malin"], result.Written);
    }

    [Fact]
    public async Task A_chapter_that_fails_does_not_stop_the_others()
    {
        Func<ModelQuestion, string> good = _model.Answer;
        _model.Answer = q => q.Text.Contains("The road was empty.", StringComparison.Ordinal) ? "no" : good(q);

        AnalysisResult result = await RunAsync("Stone Lantern", SampleBook.Chapters);

        Assert.Equal(1, result.FailedPassages);
        Assert.Equal(["Malin"], result.Written);
    }

    [Fact]
    public async Task A_file_that_is_in_use_for_a_moment_does_not_lose_an_answer()
    {
        _store.FailingSaves = 2;

        AnalysisResult result = await RunAsync("Stone Lantern", SampleBook.Chapters);

        Assert.Equal(0, result.FailedPassages);
        Assert.Equal(["passage", "passage", "profile"], _model.Questions.Select(q => q.ShapeName));
        Assert.Equal(["Malin"], result.Written);
    }

    [Fact]
    public async Task Two_failures_in_a_row_stop_the_run()
    {
        _model.Answer = _ => "no";

        await Assert.ThrowsAsync<DataException>(() => RunAsync("Stone Lantern", SampleBook.Chapters));

        Assert.Equal(4, _model.Questions.Count);
    }

    [Fact]
    public async Task The_next_book_adds_its_facts_to_the_same_character()
    {
        await RunAsync("Stone Lantern", SampleBook.Chapters);
        _model.Answer = q => q.ShapeName == "profile"
            ? FakeLanguageModel.ProfileOf("""{"Eyes":"green"}""")
            : """{"characters":[{"name":"Malin","aliases":["Captain Malin"],"facts":[{"field":"Eyes","value":"green","quote":"her green eyes"}]}]}""";

        await RunAsync("Salt Lantern", [new("Chapter 1", "Malin closed her green eyes.")]);

        Assert.Equal(5, Malin.Facts.Count);
        Assert.Equal("green", Malin.Get(CharacterField.Eyes));
        Assert.Equal("short black hair", Malin.Get(CharacterField.Hair));
        Assert.Contains("Known characters: Malin", _model.Questions[^2].Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Two_books_in_one_run_give_one_profile_with_the_facts_of_both()
    {
        BookChapters[] books = [new(new Book("Salt Lantern"), SampleBook.Chapters), new(new Book("Stone Lantern"), SampleBook.Chapters)];
        foreach (BookChapters book in books)
        {
            await _store.AddBookAsync(Project, book.Book.Title, book.Chapters, TestContext.Current.CancellationToken);
        }

        var request = new AnalysisRequest(Project, books, Characters: null, new ModelServer("ollama", "http://localhost", "qwen"));
        AnalysisResult result = await Analysis.RunAsync(request, _progress.Add, TestContext.Current.CancellationToken);

        Assert.Equal(["Malin"], result.Written);
        Assert.Single(_model.Questions, q => q.ShapeName == "profile");
        Assert.Equal(["Salt Lantern", "Stone Lantern"], Malin.Chapters.Select(c => c.Book).Distinct());
        Assert.Equal(
            ["Salt Lantern, Chapter 1", "Salt Lantern, Chapter 2", "Stone Lantern, Chapter 1", "Stone Lantern, Chapter 2", "Malin"],
            _progress.Select(p => p.Subject));
    }

    [Fact]
    public async Task An_edit_during_the_run_stays()
    {
        Func<ModelQuestion, string> good = _model.Answer;
        _model.Answer = q =>
        {
            if (q.ShapeName == "profile")
            {
                _store.SaveCharacter(Project, SampleBook.Character("Malin", (CharacterField.Hair, "red")) with { IsEdited = true });
            }

            return good(q);
        };

        await RunAsync("Stone Lantern", SampleBook.Chapters);

        Assert.Equal("red", Malin.Get(CharacterField.Hair));
        Assert.Equal("Scout", Malin.Get(CharacterField.Role));
    }

    [Fact]
    public async Task A_character_that_changes_gets_personas_with_their_chapters()
    {
        _model.Answer = q => q.ShapeName switch
        {
            "profile" => FakeLanguageModel.ProfileOf("""{"Role":"Scout"}"""),
            "personas" => $$"""
                {"personas":[{"name":"Scout","chapters":[1],"fields":{},"voice":{"speaks":"same"} },
                  {"name":"Herald","chapters":[2],"fields":{"Eyes":"white"},"voice":{{FakeLanguageModel.Voice}}
                  }]}
                """,
            _ => """
                {"characters":[{"name":"Malin","aliases":[],"facts":[
                  {"field":"Changes","value":"dies","quote":"Malin died there"},{"field":"Role","value":"a","quote":"Malin died there"},
                  {"field":"Role","value":"b","quote":"Malin died there"},{"field":"Role","value":"c","quote":"Malin died there"}]}]}
                """,
        };

        await RunAsync("Stone Lantern", [new("Chapter 1", "Malin died there."), new("Chapter 2", "So Malin died there!")]);

        Assert.Equal([SampleBook.Chapter("Chapter 1"), SampleBook.Chapter("Chapter 2")], Malin.Chapters);
        Assert.Equal(["Scout", "Herald"], Malin.Personas.Select(p => p.Name));
        Assert.Equal([SampleBook.Chapter("Chapter 2")], Malin.Personas[1].Chapters);
        Assert.Null(Malin.Personas[0].Voice);
        Assert.Equal(FakeLanguageModel.VoiceText, Malin.Personas[1].Fields[CharacterField.VoiceDescription]);
        Assert.Contains("[1] Changes: dies", _model.Questions[^1].Text, StringComparison.Ordinal);
        ModelJob[] jobs = [ModelJob.ReadEveryWord, ModelJob.ReadEveryWord, ModelJob.WriteProfile, ModelJob.WriteProfile];
        Assert.Equal(jobs, _model.Questions.Select(q => q.Job));
    }

    [Fact]
    public async Task A_character_that_does_not_change_costs_no_question_about_personas()
    {
        await RunAsync("Stone Lantern", SampleBook.Chapters);

        Assert.DoesNotContain(_model.Questions, q => q.ShapeName == "personas");
    }

    [Fact]
    public async Task A_run_leaves_the_timeline_of_the_user_as_it_is()
    {
        var story = new StoryTimeline { Events = [new StoryEvent("She rests.", ["Malin"], Chapter: null)] };
        _store.SaveTimeline(Project, story);

        await RunAsync("Stone Lantern", SampleBook.Chapters);

        Assert.Same(story, _store.GetTimeline(Project));
    }
}
