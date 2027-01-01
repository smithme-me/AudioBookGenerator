using AudioBookGenerator.Core.Books;
using AudioBookGenerator.Core.Casting;
using AudioBookGenerator.Data;
using AudioBookGenerator.Tests;

namespace AudioBookGenerator.Core.Tests;

/// <summary>The parts of a chapter that are about one character.</summary>
public sealed class MentionsTests
{
    private static readonly CastName s_greg = new("Greg", ["Greg"], ["Captain", "Cpt"], IsAnimal: false, 9);
    private static readonly CastName s_joel = new("Joel", ["Joel"], ["Captain"], IsAnimal: false, 5);
    private static readonly BookCast s_cast = new("id", [s_greg, s_joel]);

    private static readonly string[] s_rain = [.. Enumerable.Range(1, 40).Select(i => $"Rain {i}.")];

    private static string? Cut(params string[] paragraphs) =>
        Snippets.Of(s_greg, s_cast, new ChapterText("Chapter 1", string.Join("\n\n", paragraphs)))?.Content;

    [Theory]
    [InlineData("The captain slept.", true)]
    [InlineData("\"Yes, Captain.\"", true)]
    [InlineData("So the captain slept.", true)]
    [InlineData("\"Cpt., wake up!\"", true)]
    [InlineData("Captain Joel slept.", false)]
    [InlineData("The captains slept.", false)]
    [InlineData("A captain of industry.", false)]
    public void A_title_near_the_name_means_the_character(string text, bool isMeant) =>
        Assert.Equal(isMeant ? [0, 1] : [0], Mentions.Of(s_greg, s_cast, ["Greg came.", text]));

    [Fact]
    public void A_title_belongs_to_the_nearest_holder() =>
        Assert.Equal([0, 1], Mentions.Of(s_greg, s_cast, ["Greg came.", "The captain sat.", "Rain.", "The captain sang.", "Joel came."]));

    [Fact]
    public void A_title_far_from_the_name_means_nobody() =>
        Assert.Equal([0], Mentions.Of(s_greg, s_cast, ["Greg came.", .. s_rain, "The captain sang."]));

    [Fact]
    public void A_name_inside_another_word_is_not_the_name() =>
        Assert.Equal([1], Mentions.Of(s_greg, s_cast, ["Gregory came.", "Greg's boots."]));

    [Fact]
    public void A_cut_has_the_paragraphs_around_the_name() =>
        Assert.Equal("[...]\n\nRain 40.\n\nGreg came.\n\nHe sat.", Cut([.. s_rain, "Greg came.", "He sat.", "Rain."]));

    [Fact]
    public void A_description_can_be_farther_from_the_name() =>
        Assert.Equal("Greg came.\n\nRain.\n\n[...]\n\nHis hair was black.", Cut("Greg came.", "Rain.", "Rain.", "His hair was black.", "Rain."));

    [Fact]
    public void The_looks_near_another_creature_are_not_in_the_cut()
    {
        var flint = new CastName("Flint", ["Flint"], [], IsAnimal: true, 1);
        var star = new CastName("Star", ["Star"], [], IsAnimal: true, 9);
        string text = "Flint was dead.\n\nRain.\n\nRain.\n\nStar had copper feathers.\n\nHer own feathers had been gold.";

        Assert.Equal(
            "Flint was dead.\n\nRain.\n\n[...]\n\nHer own feathers had been gold.",
            Snippets.Of(flint, new BookCast("id", [flint, star]), new ChapterText("Chapter 1", text))?.Content);
    }

    [Fact]
    public void A_chapter_without_the_character_has_no_cut() => Assert.Null(Cut("The captain slept."));

    [Fact]
    public void A_long_chapter_gives_its_start_its_looks_and_a_part_of_the_rest()
    {
        string[] chapter = [.. Enumerable.Range(1, 300).Select(i => $"Greg {i} {SampleBook.Words(30)}{(i == 250 ? " his beard" : "")}")];

        string cut = Cut(chapter) ?? "";

        Assert.InRange(Prose.CountWords(cut), 1800, 2100);
        Assert.StartsWith("Greg 1 ", cut, StringComparison.Ordinal);
        Assert.Contains("beard", cut, StringComparison.Ordinal);
        Assert.Contains("Greg 151 ", cut, StringComparison.Ordinal);
    }

    [Fact]
    public void Each_character_has_its_own_cut_of_the_same_text()
    {
        var chapter = new ChapterText("Chapter 1", "Greg and Joel.");

        Assert.NotEqual(Snippets.Of(s_greg, s_cast, chapter)?.Id, Snippets.Of(s_joel, s_cast, chapter)?.Id);
    }
}
