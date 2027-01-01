using AudioBookGenerator.Core.Casting;
using AudioBookGenerator.Data;
using AudioBookGenerator.Tests;

namespace AudioBookGenerator.Core.Tests;

/// <summary>The names that the app finds in a book without the model.</summary>
public sealed class NameScanTests
{
    private static IReadOnlyList<NameUse> Scan(string text) => NameScan.Find([new ChapterText("Chapter 1", text)]);

    private static string[] Words(string text) => [.. Scan(text).Select(u => u.Word).Order(StringComparer.Ordinal)];

    [Theory]
    [InlineData("Then Malin left. Dust rose behind her.", "Malin")]
    [InlineData("Malin left. Dust rose.")]
    [InlineData("\"Dust,\" said Joel. \u201cWhere?\u201d Nobody knew.", "Joel")]
    [InlineData("\"Go,\" Malin said. \"Go!\" Everybody ran.", "Malin")]
    [InlineData("She saw the Hall, and the hall was a hall.")]
    [InlineData("She saw MALIN on the wall.")]
    [InlineData("It was Malin's falcon, and O'Brien laughed, and Mac\u2019ara too.", "Mac\u2019ara", "Malin", "O'Brien")]
    public void A_name_has_its_capital_inside_a_sentence(string text, params string[] words) => Assert.Equal(words, Words(text));

    [Fact]
    public void A_name_counts_everywhere_when_it_is_known()
    {
        NameUse malin = Assert.Single(Scan("Malin left. Malin ran. Then Malin fell."));

        Assert.Equal(3, malin.Count);
    }

    [Fact]
    public void A_usual_word_before_names_is_a_title()
    {
        IReadOnlyList<NameUse> uses = Scan("The captain slept. A captain, any captain. So Captain Greg woke, and Captain Joel too.");

        Assert.Equal(["Captain", "Greg", "Joel"], uses.Select(u => u.Word).Order(StringComparer.Ordinal));
        Assert.Equal(1, uses.Single(u => u.Word == "Greg").Before["Captain"]);
        Assert.Equal(["Captain Greg", "Captain Joel"], uses.Single(u => u.Word == "Captain").Forms);
    }

    [Fact]
    public void A_short_form_with_a_full_stop_does_not_end_the_sentence()
    {
        IReadOnlyList<NameUse> uses = Scan("They saw Cpt. Greg. They heard Cpt. Greg speak. Rain fell on Cpt. Greg too.");

        Assert.Equal(["Cpt", "Greg"], uses.Select(u => u.Word).Order(StringComparer.Ordinal));
        Assert.Equal(["Cpt. Greg"], uses.Single(u => u.Word == "Greg").Forms);
    }

    [Fact]
    public void The_longer_names_stay_in_one_sentence()
    {
        IReadOnlyList<NameUse> uses = Scan("It was Marshal Edric of Willow Hall. Joel knew. So Joel knew Edric. Joel left.");

        Assert.Equal(["Marshal Edric of Willow Hall"], uses.Single(u => u.Word == "Edric").Forms);
        Assert.Empty(uses.Single(u => u.Word == "Joel").Forms);
    }

    [Fact]
    public void A_long_book_needs_more_than_one_use()
    {
        string text = $"{SampleBook.Words(40_000)}\n\nThen Malin, and Malin, and Malin. Then Joel.";

        Assert.Equal(["Malin"], Words(text));
    }

    [Fact]
    public void The_samples_are_short_and_have_the_name()
    {
        string line = $"{SampleBook.Words(100)} and Malin {SampleBook.Words(100)}";

        NameUse malin = Assert.Single(Scan(string.Join("\n\n", Enumerable.Repeat(line, 20))));

        string sample = Assert.Single(malin.Samples);
        Assert.Contains(" Malin ", sample, StringComparison.Ordinal);
        Assert.InRange(sample.Length, 100, 220);
    }
}
