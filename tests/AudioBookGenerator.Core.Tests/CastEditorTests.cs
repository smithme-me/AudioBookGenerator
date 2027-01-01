using AudioBookGenerator.Core.Casting;
using AudioBookGenerator.Data;
using AudioBookGenerator.Tests;

namespace AudioBookGenerator.Core.Tests;

/// <summary>The user's corrections of the characters that the books name.</summary>
public sealed class CastEditorTests
{
    private const string Project = "The Voyage";

    private readonly FakeProjectStore _store = new();
    private readonly List<Book> _books = [];

    public CastEditorTests() => _store.CreateProject(Project);

    private CastEditor Editor => new(_store, TimeProvider.System);

    private IReadOnlyList<(Book Book, BookCast Cast)> Saved => [.. _books.Select(b => (b, Assert.IsType<BookCast>(_store.GetCast(Project, b))))];

    private IReadOnlyList<CastName> Joined => SeriesCast.Join([.. Saved.Select(b => b.Cast)]);

    private static CastName Person(string name, int count, params string[] keys) => new(name, keys, [], IsAnimal: false, count);

    private async Task AddAsync(string text, params CastName[] cast)
    {
        string title = $"Book {_books.Count + 1}";
        _books.Add(await _store.AddBookAsync(Project, title, [new("Chapter 1", text)], TestContext.Current.CancellationToken));
        _store.SaveCast(Project, _books[^1], new BookCast(title, cast));
    }

    private Task MergeAsync(string first, string second) => Editor.MergeAsync(
        Project, Saved, Joined.Single(c => c.Name == first), Joined.Single(c => c.Name == second), TestContext.Current.CancellationToken);

    private Task SeparateAsync(string name, string word) =>
        Editor.SeparateAsync(Project, Saved, Joined.Single(c => c.Name == name), word, TestContext.Current.CancellationToken);

    [Fact]
    public async Task Two_characters_of_one_book_become_one_with_the_name_of_the_most_used()
    {
        CastName oliver = Person("Oliver Barnes", 15, "Barnes") with { Titles = ["Mr"] };
        await AddAsync("", Person("Ollie Barnes", 600, "Ollie"), Person("Nolan", 200, "Nolan"), oliver);

        await MergeAsync("Oliver Barnes", "Ollie Barnes");

        Assert.Equal([("Ollie Barnes", 615), ("Nolan", 200)], Joined.Select(c => (c.Name, c.Count)));
        Assert.Equal(["Ollie", "Barnes", "Oliver Barnes"], Joined[0].Keys);
        Assert.Equal(["Mr"], Joined[0].Titles);
        Assert.Equal("Book 1", Saved[0].Cast.TextId);
    }

    [Fact]
    public async Task Characters_of_different_books_become_one_in_each_order_of_the_books()
    {
        await AddAsync("", Person("Anna Tyne", 10, "Anna"), Person("Walter", 5, "Walter"));
        await AddAsync("", Person("Walter", 40, "Walter"), Person("Anna Hobbs", 30, "Anna"));
        await AddAsync("", Person("Anna Tyne", 7, "Anna"));

        await MergeAsync("Anna Tyne", "Anna Hobbs");

        Assert.Equal([("Anna Hobbs", 47), ("Walter", 45)], Joined.Select(c => (c.Name, c.Count)).OrderByDescending(c => c.Count));
        Assert.All(Saved, b => Assert.Contains(b.Cast.Characters, c => c.Name == "Anna Hobbs"));
    }

    [Fact]
    public async Task A_merge_leaves_the_other_books_as_they_are()
    {
        await AddAsync("", Person("Ollie", 600, "Ollie"));
        await AddAsync("", Person("Ollie", 500, "Ollie"), Person("Oliver", 3, "Oliver"));
        BookCast before = Saved[0].Cast;

        await MergeAsync("Ollie", "Oliver");

        Assert.Same(before, Saved[0].Cast);
        Assert.Equal(1103, Assert.Single(Joined).Count);
    }

    [Fact]
    public async Task A_character_that_is_not_in_the_list_changes_nothing()
    {
        await AddAsync("", Person("Ollie", 600, "Ollie"), Person("Nolan", 200, "Nolan"));

        await Editor.MergeAsync(Project, Saved, Joined[0], Person("Galen", 1, "Galen"), TestContext.Current.CancellationToken);

        Assert.Equal(["Ollie", "Nolan"], Joined.Select(c => c.Name));
    }

    [Fact]
    public async Task A_separated_name_is_a_character_with_its_own_uses_in_each_book()
    {
        await AddAsync("Cat met Catherine. Catherine left.", Person("Cat Sterling", 3, "Cat", "Catherine"));
        await AddAsync("Then Catherine came.", Person("Cat Sterling", 1, "Catherine"));
        Assert.Equal(["Cat", "Catherine"], SeriesCast.SeparableWords([.. Saved.Select(b => b.Cast)], Joined[0]));

        await SeparateAsync("Cat Sterling", "Catherine");

        Assert.Equal([("Catherine", 3), ("Cat Sterling", 1)], Joined.Select(c => (c.Name, c.Count)));
        Assert.Equal(["Cat"], Joined[1].Keys);
    }

    [Fact]
    public async Task The_only_word_and_the_main_name_cannot_be_separated()
    {
        await AddAsync("", Person("Ollie Barnes", 9, "Ollie"), Person("Gordon", 5, "Gordon", "Gordy"));
        BookCast[] casts = [.. Saved.Select(b => b.Cast)];

        Assert.Empty(SeriesCast.SeparableWords(casts, Joined[0]));
        Assert.Equal(["Gordy"], SeriesCast.SeparableWords(casts, Joined[1]));
    }

    [Fact]
    public async Task A_file_that_is_in_use_for_a_moment_does_not_stop_the_save()
    {
        await AddAsync("", Person("Ollie", 600, "Ollie"), Person("Oliver", 3, "Oliver"));
        _store.FailingSaves = 1;

        await MergeAsync("Ollie", "Oliver");

        Assert.Single(Joined);
    }
}
