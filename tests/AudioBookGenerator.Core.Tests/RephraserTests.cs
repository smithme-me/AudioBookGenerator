using AudioBookGenerator.Core.Voices;
using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Tests;

/// <summary>The spelling that the speech model gets.</summary>
public sealed class RephraserTests
{
    private static string Apply(string text, params Rephrase[] rephrases) => new Rephraser(rephrases).Apply(text);

    [Theory]
    [InlineData("Walter Tynes came.", "Walter Tines came.")]
    [InlineData("Tynes\u2019s hat, Tynes-Hall and (Tynes)", "Tines\u2019s hat, Tines-Hall and (Tines)")]
    [InlineData("TYNES", "Tines")]
    [InlineData("Tynest, McTynes, Tynes\u0301 and Tynes2", "Tynest, McTynes, Tynes\u0301 and Tynes2")]
    [InlineData("", "")]
    public void Only_the_whole_word_changes(string text, string spoken) =>
        Assert.Equal(spoken, Apply(text, new Rephrase("Tynes", "Tines")));

    [Fact]
    public void Words_without_a_capital_letter_change_in_each_case_and_a_name_does_not()
    {
        Assert.Equal("jail! jail.", Apply("Gaol! gaol.", new Rephrase("gaol", "jail")));
        Assert.Equal("Jobe did his job.", Apply("Job did his job.", new Rephrase("Job", "Jobe")));
    }

    [Fact]
    public void A_longer_phrase_wins_and_a_new_spelling_does_not_change_again()
    {
        Rephrase[] rephrases = [new("lead", "leed"), new("lead pipe", "led pipe"), new("led", "wrong")];

        Assert.Equal("leed the led pipe", Apply("lead the lead\n pipe", rephrases));
    }

    [Fact]
    public void A_straight_apostrophe_finds_a_curly_one() =>
        Assert.Equal("oh clock", Apply("o\u2019clock", new Rephrase("o'clock", "oh clock")));

    [Theory]
    [InlineData("St.", "Saint", "St. John", "Saint John")]
    [InlineData("a(b", "$1 $& \\1", "an a(b here", "an $1 $& \\1 here")]
    [InlineData("[x", "y", "the [x and [", "the y and [")]
    [InlineData(".*", "y", "all of it", "all of it")]
    public void Signs_have_no_special_meaning(string words, string spoken, string text, string result) =>
        Assert.Equal(result, Apply(text, new Rephrase(words, spoken)));

    [Theory]
    [InlineData("", "x")]
    [InlineData("  ", "x")]
    [InlineData("word", "")]
    [InlineData("word", " ")]
    public void A_rephrase_without_one_of_its_texts_changes_nothing(string words, string spoken) =>
        Assert.Equal("a word here", Apply("a word here", new Rephrase(words, spoken)));
}
