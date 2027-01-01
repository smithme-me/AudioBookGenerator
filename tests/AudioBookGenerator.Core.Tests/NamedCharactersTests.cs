using AudioBookGenerator.Core.Analysis;
using AudioBookGenerator.Core.Casting;
using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Tests;

/// <summary>The chapters of the characters that the books name.</summary>
public sealed class NamedCharactersTests
{
    private static CastName Person(string name, params string[] keys) => new(name, [name, .. keys], [], IsAnimal: false, Count: 1);

    private static (BookChapters Book, BookCast Cast) Book(string title, CastName[] cast, params string[] texts) =>
        (new BookChapters(new Book(title), [.. texts.Select((t, i) => new ChapterText($"Chapter {i + 1}", t))]), new BookCast("id", cast));

    private static IEnumerable<string> ChaptersOf(IReadOnlyList<NamedCharacter> named, string name) =>
        named.Single(n => n.Cast.Name == name).Chapters.Select(c => $"{c.Book}: {c.Chapter}").Order(StringComparer.Ordinal);

    [Fact]
    public void No_book_gives_no_character() => Assert.Empty(NamedCharacters.Of([]));

    [Fact]
    public void Only_a_whole_word_with_its_capital_letter_names_a_character()
    {
        (BookChapters Book, BookCast Cast) book = Book("A", [Person("Star")], "He saw a star.", "He saw Star.", "The Starlit door.");

        IReadOnlyList<NamedCharacter> named = NamedCharacters.Of([book]);

        Assert.Equal(["A: Chapter 2"], ChaptersOf(named, "Star"));
    }

    [Fact]
    public void A_character_of_two_books_has_the_words_of_each_book_only_in_that_book()
    {
        IReadOnlyList<NamedCharacter> named = NamedCharacters.Of(
        [
            Book("A", [Person("Malin")], "Malin left.", "Mali left."),
            Book("B", [Person("Malin", "Mali")], "Mali left."),
        ]);

        Assert.Equal(["A: Chapter 1", "B: Chapter 1"], ChaptersOf(named, "Malin"));
    }

    [Theory]
    [InlineData(150, 10, Importance.Main)]
    [InlineData(149, 10, Importance.Side)]
    [InlineData(900, 9, Importance.Side)]
    [InlineData(30, 3, Importance.Side)]
    [InlineData(29, 50, Importance.Minor)]
    [InlineData(900, 2, Importance.Minor)]
    [InlineData(900, 1, Importance.OneOff)]
    [InlineData(1, 0, Importance.OneOff)]
    public void The_uses_and_the_chapters_together_give_the_importance(int uses, int chapters, Importance importance)
    {
        CastName[] cast = [Person("Mac") with { Count = 1000 }, Person("Kell") with { Count = uses }];
        string[] texts = [.. Enumerable.Range(0, 100).Select(i => i < chapters ? "Mac met Kell." : "Mac left.")];

        IReadOnlyList<NamedCharacter> named = NamedCharacters.Of([Book("A", cast, texts)]);

        Assert.Equal([Importance.Main, importance], named.Select(n => n.Importance));
    }
}
