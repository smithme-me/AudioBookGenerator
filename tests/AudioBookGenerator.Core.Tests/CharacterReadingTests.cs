using AudioBookGenerator.Core.Analysis;
using AudioBookGenerator.Data;
using AudioBookGenerator.Tests;

namespace AudioBookGenerator.Core.Tests;

/// <summary>A run that reads only the parts about the chosen characters.</summary>
public sealed class CharacterReadingTests
{
    private const string Project = "The Lanterns";

    private static readonly Book s_book = new("Stone Lantern");
    private static readonly CastName s_malin = new("Malin", ["Malin"], ["Scout"], IsAnimal: false, 9);
    private static readonly CastName s_flint = new("Flint", ["Flint"], [], IsAnimal: true, 5);

    private static readonly ChapterText[] s_chapters =
    [
        new("Chapter 1", FakeLanguageModel.Quote + ", and Flint had none."),
        new("Chapter 2", "The road was empty."),
        new("Chapter 3", "Then Malin came."),
    ];

    private readonly FakeProjectStore _store = new();
    private readonly FakeLanguageModel _model = new();
    private readonly List<AnalysisProgress> _progress = [];

    public CharacterReadingTests()
    {
        _store.CreateProject(Project);
        _store.SaveCast(Project, s_book, new BookCast("id", [s_malin, s_flint]));
    }

    private string[] Shapes => [.. _model.Questions.Select(q => q.ShapeName)];

    private BookAnalysis Analysis => new(_model, _store, TimeProvider.System);

    private async Task<AnalysisResult> RunAsync(params CastName[] characters)
    {
        if (_store.GetBooks(Project).Count == 0)
        {
            await _store.AddBookAsync(Project, s_book.Title, s_chapters, TestContext.Current.CancellationToken);
        }

        var server = new ModelServer("ollama", "http://localhost", "qwen");
        var request = new AnalysisRequest(Project, [new BookChapters(s_book, s_chapters)], characters, server);
        return await Analysis.RunAsync(request, _progress.Add, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task Only_the_chapters_with_the_character_are_read()
    {
        AnalysisResult result = await RunAsync(s_malin);

        Assert.Equal(["Malin"], result.Written);
        Assert.Equal(["character", "character", "profile"], Shapes);
        IEnumerable<string> read = _progress.Where(p => p.Stage == AnalysisStage.Reading).Select(p => p.Subject);
        Assert.Equal(["Chapter 1 about Malin", "Chapter 3 about Malin"], read);
        Assert.Contains("Other characters in the text: Flint, an animal or creature", _model.Questions[0].Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_search_for_the_characters_does_not_stop_the_window()
    {
        int window = Environment.CurrentManagedThreadId;

        await OneThread.RunAsync(() => RunAsync(s_malin));

        Assert.Equal(["character", "character", "profile"], Shapes);
        Assert.NotEmpty(_store.CastReaders);
        Assert.DoesNotContain(window, _store.CastReaders);
    }

    [Fact]
    public async Task The_chapters_of_a_run_are_read_until_their_text_changes_also_without_the_character()
    {
        Assert.All(s_chapters, c => Assert.False(Analysis.IsRead(Project, s_book, c)));

        await RunAsync(s_malin);

        Assert.All(s_chapters, c => Assert.True(Analysis.IsRead(Project, s_book, c)));
        Assert.False(Analysis.IsRead(Project, s_book, s_chapters[1] with { Text = "Corrected." }));
    }

    [Fact]
    public async Task A_run_with_a_bad_answer_leaves_its_chapters_unread()
    {
        Func<ModelQuestion, string> good = _model.Answer;
        _model.Answer = q => q.Text.Contains("Then Malin came.", StringComparison.Ordinal) ? "no" : good(q);

        AnalysisResult result = await RunAsync(s_malin);

        Assert.Equal(1, result.FailedPassages);
        Assert.False(Analysis.IsRead(Project, s_book, s_chapters[2]));
    }

    [Fact]
    public async Task Each_book_is_read_with_its_own_words_for_the_character()
    {
        var next = new Book("Salt Lantern");
        ChapterText[] chapters = [new("Prologue", "The Captain came."), new("End", "Nobody came.")];
        await _store.AddBookAsync(Project, next.Title, chapters, TestContext.Current.CancellationToken);
        await _store.AddBookAsync(Project, s_book.Title, s_chapters, TestContext.Current.CancellationToken);
        _store.SaveCast(Project, next, new BookCast("id", [new CastName("Malin", ["Malin", "Captain"], [], IsAnimal: false, 1)]));
        BookChapters[] books = [new(next, chapters), new(s_book, s_chapters)];

        var request = new AnalysisRequest(Project, books, [s_malin], new ModelServer("ollama", "http://localhost", "qwen"));
        await Analysis.RunAsync(request, _progress.Add, TestContext.Current.CancellationToken);

        Assert.Equal(
            ["Salt Lantern, Prologue about Malin", "Stone Lantern, Chapter 1 about Malin", "Stone Lantern, Chapter 3 about Malin"],
            _progress.Where(p => p.Stage == AnalysisStage.Reading).Select(p => p.Subject));
    }

    [Fact]
    public async Task The_next_character_costs_only_its_own_questions()
    {
        await RunAsync(s_malin);
        _model.Questions.Clear();

        await RunAsync(s_malin, s_flint);

        Assert.Equal(["character", "profile"], Shapes);
        Assert.Contains("The character: Flint, an animal or creature", _model.Questions[0].Text, StringComparison.Ordinal);
        Assert.Equal([ModelJob.ReadAboutCharacter, ModelJob.WriteProfile], _model.Questions.Select(q => q.Job));
    }

    [Fact]
    public async Task The_profile_gets_what_happens_in_each_chapter_and_keeps_the_text_of_the_user()
    {
        _model.Answer = q => q.ShapeName switch
        {
            "profile" => FakeLanguageModel.ProfileOf("""{"Species":"Human"}"""),
            _ => """
                {"aliases":[],"facts":[{"field":"Role","value":"scout","quote":"Then Malin came"}],
                 "summary":" She comes. ","with":["Flint","Malin","the girl",null]}
                """,
        };
        await RunAsync(s_malin);

        Character malin = Assert.Single(_store.GetCharacters(Project));
        Assert.Equal(["Chapter 1", "Chapter 3"], malin.Scenes.Select(s => s.Chapter.Chapter));
        Assert.All(malin.Scenes, s => Assert.Equal(("She comes.", "Flint"), (s.Text, string.Join(';', s.With))));

        _store.SaveCharacter(Project, malin with { Scenes = [malin.Scenes[0] with { Text = "", IsEdited = true }] });
        await RunAsync(s_malin);

        Assert.Equal(["", "She comes."], Assert.Single(_store.GetCharacters(Project)).Scenes.Select(s => s.Text));
    }

    [Fact]
    public async Task Notes_of_an_older_version_are_read_again_once_for_what_happens()
    {
        await RunAsync(s_malin);
        foreach ((string id, PassageNotes notes) in _store.NotesOf(Project, s_book))
        {
            _store.SaveNotes(Project, s_book, id, new PassageNotes([.. notes.Sightings.Select(s => s with { Scene = null })]));
        }

        _model.Questions.Clear();
        await RunAsync(s_malin);
        Assert.Equal(["character", "character"], Shapes);

        _model.Questions.Clear();
        await RunAsync(s_malin);
        Assert.Empty(Shapes);
    }

    [Fact]
    public async Task A_fact_of_an_older_version_about_relationships_is_in_no_question_and_costs_no_new_profile()
    {
        await RunAsync(s_malin);
        var old = new Fact(CharacterField.Relationships, "wife of Joel", "his wife", SampleBook.Chapter("Chapter 1"));
        foreach ((string id, PassageNotes notes) in _store.NotesOf(Project, s_book))
        {
            _store.SaveNotes(Project, s_book, id, new PassageNotes([.. notes.Sightings.Select(s => s with { Facts = [.. s.Facts, old] })]));
        }

        _model.Questions.Clear();
        await RunAsync(s_malin);
        Assert.Equal(["profile"], Shapes);
        Assert.DoesNotContain("wife of Joel", _model.Questions[0].Text, StringComparison.Ordinal);

        _model.Questions.Clear();
        await RunAsync(s_malin);
        Assert.Empty(Shapes);
    }

    [Fact]
    public async Task A_character_without_facts_gets_no_profile()
    {
        _model.Answer = _ => """{"aliases":[],"facts":[]}""";

        AnalysisResult result = await RunAsync(s_flint);

        Assert.Equal(["Flint"], result.Minor);
        Assert.Empty(_store.GetCharacters(Project));
    }

    [Fact]
    public async Task A_model_that_mixes_up_two_characters_does_not_join_their_profiles()
    {
        _model.Answer = q => q.ShapeName switch
        {
            "profile" => FakeLanguageModel.ProfileOf(
                q.Text.StartsWith("The character: Flint", StringComparison.Ordinal)
                    ? """{"Species":"Falcon"}"""
                    : """{"Species":"Human"}"""),
            _ => """{"aliases":["Malin","Flint","Captain Malin"],"facts":[{"field":"Hair","value":"black","quote":"Malin had short black hair"}]}""",
        };

        AnalysisResult result = await RunAsync(s_malin, s_flint);

        Assert.Equal(["Malin", "Flint"], result.Written);
        IReadOnlyList<Character> saved = _store.GetCharacters(Project);
        Assert.Equal([("Malin", "Human"), ("Flint", "Falcon")], saved.Select(c => (c.Name, c.Get(CharacterField.Species))));
        Assert.All(saved, c => Assert.Equal(["Captain Malin"], c.Aliases));
    }

    [Fact]
    public async Task A_profile_with_the_name_of_another_character_as_an_alias_is_not_replaced_by_it()
    {
        await RunAsync(s_malin);
        _store.SaveCharacter(Project, _store.GetCharacters(Project)[0] with { Aliases = ["Flint"] });

        await RunAsync(s_flint);

        Assert.Equal(["Malin", "Flint"], _store.GetCharacters(Project).Select(c => c.Name));
    }

    [Fact]
    public async Task A_character_that_was_not_chosen_keeps_its_profile()
    {
        await RunAsync(s_malin);
        _store.SaveCharacter(Project, _store.GetCharacters(Project)[0] with { Facts = [] });
        _model.Questions.Clear();

        await RunAsync(s_flint);

        Assert.Equal(["character", "profile"], Shapes);
        Assert.Equal(["Malin", "Flint"], _store.GetCharacters(Project).Select(c => c.Name));
    }

    [Theory]
    [InlineData("Malin had short black hair", 1)]
    [InlineData("Malin had no hair", 0)]
    public void A_fact_needs_a_quote_from_the_text(string quote, int facts)
    {
        string json = $$"""{"aliases":["Captain Malin","the girl","Scout"],"facts":[{"field":"Hair","value":"black","quote":"{{quote}}"}]}""";

        Sighting sighting = Answers.ReadCharacter(json, s_malin, new("id", "Chapter 1", s_chapters[0].Text), s_book.Title);

        Assert.Equal(["Captain Malin"], sighting.Aliases);
        Assert.Equal(facts, sighting.Facts.Count);
    }
}
