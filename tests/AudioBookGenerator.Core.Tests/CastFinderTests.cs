using AudioBookGenerator.Core.Analysis;
using AudioBookGenerator.Core.Casting;
using AudioBookGenerator.Data;
using AudioBookGenerator.Tests;

namespace AudioBookGenerator.Core.Tests;

/// <summary>The cast of a book, from the names to the saved list.</summary>
public sealed class CastFinderTests
{
    private const string Project = "The Lanterns";

    private static readonly ModelServer s_server = new("ollama", "http://localhost", "qwen");

    private readonly FakeProjectStore _store = new();
    private readonly FakeLanguageModel _model = new();
    private readonly List<AnalysisProgress> _progress = [];

    public CastFinderTests() => _store.CreateProject(Project);

    private CastFinder Finder => new(_model, _store, TimeProvider.System);

    private async Task<BookCast> FindAsync(string title, string text)
    {
        Book book = await _store.AddBookAsync(Project, title, [new("Chapter 1", text)], TestContext.Current.CancellationToken);
        return await FindAgainAsync(book);
    }

    private Task<BookCast> FindAgainAsync(Book book) =>
        Finder.FindAsync(Project, book, s_server, _progress.Add, TestContext.Current.CancellationToken);

    private void AnswerNames(string pairs, params (string Word, string Kind, string FullName)[] names)
    {
        string entries = string.Join(",", names.Select(n => $$"""{"word":"{{n.Word}}","kind":"{{n.Kind}}","fullName":"{{n.FullName}}"}"""));
        _model.Answer = q => q.ShapeName == "pairs" ? $$"""{"pairs":[{{pairs}}]}""" : $$"""{"names":[{{entries}}]}""";
    }

    [Fact]
    public async Task The_words_of_one_character_become_one_entry_with_its_titles()
    {
        AnswerNames(
            "", ("Greg", "person", "Greg Miller"), ("Miller", "person", "Greg Miller"), ("Captain", "title", "Captain"),
            ("Cpt", "title", "captain"), ("Aunt", "title", "Aunt"), ("Rex", "animal", ""), ("Leeds", "other", ""), ("Ada", "person", "Ada"));

        BookCast cast = await FindAsync("Stone Lantern", "So Captain Greg Miller and Greg went to Leeds with Rex. A Cpt, and Aunt Ada.");

        Assert.Equal(["Greg Miller", "Rex", "Ada"], cast.Characters.Select(c => c.Name));
        CastName greg = cast.Characters[0];
        Assert.Equal(["Greg", "Miller"], greg.Keys);
        Assert.Equal(["Captain", "Cpt"], greg.Titles);
        Assert.Equal(3, greg.Count);
        Assert.True(cast.Characters[1].IsAnimal);
        Assert.Equal(["Aunt"], cast.Characters[2].Titles);
    }

    [Fact]
    public async Task A_word_for_two_characters_is_a_key_of_neither()
    {
        AnswerNames(
            "", ("Miller", "person", "Greg Miller"), ("Miller", "person", "Ada Miller"), ("Greg", "person", "Greg Miller"),
            ("Ada", "person", "Ada Miller"));

        BookCast cast = await FindAsync("Stone Lantern", "So Greg Miller met Ada Miller.");

        Assert.Equal(["Ada, Ada Miller", "Greg, Greg Miller"], cast.Characters.Select(c => string.Join(", ", c.Keys.Order())).Order());
    }

    [Theory]
    [InlineData("yes", "Kell")]
    [InlineData("no", "Kell", "Kellan")]
    public async Task Names_that_look_like_each_other_are_a_question_of_their_own(string same, params string[] names)
    {
        AnswerNames($$"""{"number":1,"same":"{{same}}"},{"number":7,"same":"yes"}""", ("Kell", "person", "Kell"), ("Kellan", "person", "Kellan"));

        BookCast cast = await FindAsync("Stone Lantern", "Then Kell and Kell came, and Kellan too.");

        Assert.Equal(names, cast.Characters.Select(c => c.Name));
        Assert.Contains("Kell (2 times) and Kellan (1 times)", _model.Questions[^1].Text, StringComparison.Ordinal);
        Assert.All(_model.Questions, q => Assert.Equal(ModelJob.FindCharacters, q.Job));
    }

    [Theory]
    [InlineData("Greg Miller", "Greg Alan Miller")]
    [InlineData("Greg Miller Alan", "Greg Alan Miller")]
    [InlineData("Greg Miller", "Gregory Miller")]
    public async Task Two_forms_of_one_full_name_are_one_character(string fullOfFirst, string fullOfLast)
    {
        AnswerNames("""{"number":1,"same":"yes"}""", ("Greg", "person", fullOfFirst), ("Miller", "person", fullOfLast));

        BookCast cast = await FindAsync("Stone Lantern", "So Greg Miller came, and Greg left. Then Mr Miller and Greg met.");

        CastName greg = Assert.Single(cast.Characters);
        Assert.Equal(fullOfFirst, greg.Name);
        Assert.Equal(["Greg", "Miller"], greg.Keys);
    }

    [Fact]
    public async Task Two_forms_of_a_full_name_stay_two_characters_when_the_model_says_so()
    {
        AnswerNames("""{"number":1,"same":"no"}""", ("Greg", "person", "Greg Miller"), ("Miller", "person", "Greg Miller Junior"));

        BookCast cast = await FindAsync("Stone Lantern", "So Greg met young Miller.");

        Assert.Equal(["Greg Miller", "Greg Miller Junior"], cast.Characters.Select(c => c.Name).Order());
    }

    [Fact]
    public async Task Members_of_one_family_are_no_question()
    {
        AnswerNames("", ("Greg", "person", "Greg Miller"), ("Ada", "person", "Ada Miller"), ("Miller", "person", "Greg Miller"));

        BookCast cast = await FindAsync("Stone Lantern", "So Greg Miller met Ada and Ada.");

        Assert.Equal(["Ada Miller", "Greg Miller"], cast.Characters.Select(c => c.Name).Order());
        Assert.DoesNotContain(_model.Questions, q => q.ShapeName == "pairs");
    }

    [Fact]
    public async Task A_word_for_two_characters_joins_neither_to_another_form_of_its_name()
    {
        AnswerNames(
            """{"number":1,"same":"yes"}""", ("Miller", "person", "Ada Miller"), ("Miller", "person", "Greg Miller"),
            ("Greg", "person", "Greg Alan Miller"), ("Ada", "person", "Ada Miller"));

        BookCast cast = await FindAsync("Stone Lantern", "So Greg Miller met Ada Miller.");

        Assert.DoesNotContain(cast.Characters, c => c.Keys.Contains("Greg") && c.Keys.Contains("Ada"));
    }

    [Fact]
    public async Task A_title_that_often_stands_before_a_family_name_shows_a_person()
    {
        AnswerNames("", ("Miller", "other", ""), ("Father", "title", "Father"), ("Aunt", "title", "Aunt"));

        BookCast cast = await FindAsync("Stone Lantern", "So Father Miller met Aunt Miller. Then Father Miller and Father Miller left the Millers.");

        CastName father = Assert.Single(cast.Characters);
        Assert.Equal(("Father Miller", 3), (father.Name, father.Count));
        Assert.Equal(["Father Miller"], father.Keys);
    }

    [Fact]
    public async Task The_same_text_is_asked_once_and_a_corrected_text_again()
    {
        AnswerNames("", ("Malin", "person", "Malin"));
        await FindAsync("Stone Lantern", "So Malin left.");
        var book = new Book("Stone Lantern");

        await FindAgainAsync(book);

        Assert.Single(_model.Questions);
        Assert.Equal([new(AnalysisStage.Names, 1, 1, "Stone Lantern")], _progress);
        Assert.NotNull(Finder.GetSaved(Project, book, [new("Chapter 1", "So Malin left.")]));
        Assert.Null(Finder.GetSaved(Project, book, [new("Chapter 1", "So Malin stayed.")]));
    }

    [Fact]
    public async Task Find_again_replaces_the_list_and_keeps_the_old_one_after_a_failure()
    {
        AnswerNames("", ("Malin", "person", "Malin"));
        await FindAsync("Stone Lantern", "So Malin left.");
        var book = new Book("Stone Lantern");
        AnswerNames("", ("Malin", "person", "Malin Ash"));

        _model.Error = new HttpRequestException("No connection.");
        await Assert.ThrowsAsync<HttpRequestException>(FindOnceMoreAsync);
        Assert.Equal("Malin", _store.GetCast(Project, book)?.Characters[0].Name);

        _model.Error = null;
        await FindOnceMoreAsync();
        Assert.Equal("Malin Ash", _store.GetCast(Project, book)?.Characters[0].Name);

        Task FindOnceMoreAsync() => Finder.FindAgainAsync(Project, book, s_server, _progress.Add, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task Words_that_the_model_adds_are_dropped()
    {
        AnswerNames("", ("Malin", "person", "Malin"), ("Galen", "person", "Galen"));

        BookCast cast = await FindAsync("Stone Lantern", "So Malin left.");

        Assert.Equal("Malin", Assert.Single(cast.Characters).Name);
    }

    [Fact]
    public async Task A_book_without_names_has_an_empty_cast_and_no_question()
    {
        BookCast cast = await FindAsync("Stone Lantern", "nobody came.");

        Assert.Empty(cast.Characters);
        Assert.Empty(_model.Questions);
    }
}
