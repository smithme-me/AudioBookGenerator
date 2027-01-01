using AudioBookGenerator.Core.Casting;
using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Tests;

/// <summary>One list from the characters of several books.</summary>
public sealed class SeriesCastTests
{
    private static CastName Person(string name, int count, params string[] keys) => new(name, [name, .. keys], [], IsAnimal: false, count);

    private static IReadOnlyList<CastName> Join(params CastName[][] books) => SeriesCast.Join([.. books.Select(b => new BookCast("id", b))]);

    [Fact]
    public void No_book_gives_no_character() => Assert.Empty(Join());

    [Fact]
    public void A_character_of_two_books_is_one_entry_with_all_its_names()
    {
        IReadOnlyList<CastName> cast = Join([Person("Joel", 6), Person("Malin", 5, "Scout")], [Person("Malin", 4, "Captain")]);

        Assert.Equal([("Malin", 9), ("Joel", 6)], cast.Select(c => (c.Name, c.Count)));
        Assert.Equal(["Malin", "Scout", "Captain"], cast[0].Keys);
    }

    [Fact]
    public void The_name_comes_from_the_book_that_uses_the_character_most()
    {
        IReadOnlyList<CastName> cast = Join([Person("Greg", 2)], [Person("Greg Miller", 30, "Greg")]);

        Assert.Equal("Greg Miller", Assert.Single(cast).Name);
    }

    [Fact]
    public void Two_forms_of_a_full_name_with_a_shared_word_are_one_character()
    {
        CastName inFirst = new("Greg Miller Alan", ["Greg"], [], IsAnimal: false, 9);
        CastName inSecond = new("Greg Miller", ["Greg", "Miller"], [], IsAnimal: false, 5);

        CastName greg = Assert.Single(Join([inFirst], [inSecond]));

        Assert.Equal(("Greg Miller Alan", 14), (greg.Name, greg.Count));
        Assert.Equal(["Greg", "Miller", "Greg Miller"], greg.Keys);
    }

    [Theory]
    [InlineData("Greg Miller", "Greg", "Ada Miller", "Miller")]
    [InlineData("Greg Miller", "Miller", "Ada Miller", "Miller")]
    [InlineData("Greg Miller", "Greg Miller", "Greg Miller Junior", "Junior")]
    public void Other_full_names_stay_two_characters(string first, string firstKey, string second, string secondKey) =>
        Assert.Equal(2, Join([new(first, [firstKey], [], IsAnimal: false, 9)], [new(second, [secondKey], [], IsAnimal: false, 5)]).Count);

    [Fact]
    public void Two_characters_of_one_book_stay_two()
    {
        IReadOnlyList<CastName> cast = Join([Person("Miller", 9)], [Person("Greg", 5, "Miller"), Person("Ada", 4, "Miller")]);

        Assert.Equal([("Miller", 14), ("Ada", 4)], cast.Select(c => (c.Name, c.Count)));
    }

    [Fact]
    public void The_same_name_wins_from_a_shared_word()
    {
        IReadOnlyList<CastName> cast = Join([Person("Greg Miller", 9, "Miller")], [Person("Ada", 5, "Miller"), Person("Greg Miller", 4)]);

        Assert.Equal([("Greg Miller", 13), ("Ada", 5)], cast.Select(c => (c.Name, c.Count)));
    }

    [Fact]
    public void A_creature_in_only_one_of_the_books_is_a_person()
    {
        IReadOnlyList<CastName> cast = Join([Person("Flint", 5) with { IsAnimal = true }], [Person("Flint", 5)]);

        Assert.False(Assert.Single(cast).IsAnimal);
    }
}
