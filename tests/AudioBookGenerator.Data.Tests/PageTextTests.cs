using AudioBookGenerator.Data.Books;

namespace AudioBookGenerator.Data.Tests;

/// <summary>The paragraphs of pages. A letter is 1 wide and 2 high here, and a full line has 40 letters.</summary>
public sealed class PageTextTests
{
    private const string Full = "Abcdefg hijklmn opqrstu vwxyzab cdefghi.";

    /// <summary>A space at the start moves the line to the right, and one at the end is the mark of a wrapped line.</summary>
    private static PageLine[] Page(double scale, params string[] lines) => [.. lines.Select((text, i) =>
    {
        string words = text.Trim();
        double left = (10 + text.Length - text.TrimStart().Length) * scale;
        return new PageLine(words, left, left + (words.Length * scale), (100 - (i * 2)) * scale, 2 * scale)
        {
            FirstWord = (words.Split(' ')[0].Length + 1) * scale,
            HasSpace = text.EndsWith(' '),
        };
    })];

    private static string[] Read(params PageLine[][] pages) => [.. PageText.Paragraphs(pages)];

    [Fact]
    public void A_line_that_ends_before_its_time_ends_the_paragraph() =>
        Assert.Equal([$"{Full} Short.", "Next one."], Read(Page(1, Full, "Short.", "Next one.")));

    [Fact]
    public void A_line_that_goes_on_in_small_letters_does_not() =>
        Assert.Equal([$"{Full} He said that the lord is dead."], Read(Page(1, Full, "He said that the lord", "is dead.")));

    [Fact]
    public void An_indented_line_starts_a_paragraph() =>
        Assert.Equal([$"{Full} {Full}", $"{Full} {Full}"], Read(Page(1, Full, Full, "   " + Full, Full)));

    [Fact]
    public void Two_quotes_have_two_speakers() =>
        Assert.Equal([Full + "'", "'" + Full], Read(Page(1, Full + "'", "'" + Full)));

    [Fact]
    public void The_spaces_of_a_word_processor_tell_the_ends()
    {
        string[] wrapped = [.. Enumerable.Repeat(Full + " ", 12)];

        string[] paragraphs = Read(Page(1, [.. wrapped, Full, .. wrapped, "End.", "Last."]));

        Assert.Equal([string.Concat(wrapped) + Full, string.Concat(wrapped) + "End.", "Last."], paragraphs);
    }

    [Fact]
    public void Pages_with_another_scale_follow_the_same_rules() =>
        Assert.Equal([$"{Full} {Full} Short.", $"Next {Full}"], Read(Page(1, Full, Full), Page(2, "Short.", "Next " + Full)));

    [Theory]
    [InlineData("the scout took the silver-", "gray one.", "the scout took the silver-gray one.")]
    [InlineData("the scout did not under-", "stand it.", "the scout did not understand it.")]
    [InlineData("the scout did not under\u00AD", "stand it.", "the scout did not understand it.")]
    public void A_cut_word_is_whole_again(string first, string second, string whole) =>
        Assert.EndsWith(whole, Read(Page(1, "A silver-gray cloak and more words here", first, second))[^1], StringComparison.Ordinal);

    [Fact]
    public void Titles_and_page_numbers_go_but_the_numbers_of_chapters_stay()
    {
        PageLine[][] pages =
            [.. Enumerable.Range(1, 12).Select(i => Page(1, $"STONE LANTERN {i}", i % 4 == 0 ? $"{i / 4}" : Full, Full, $"{i + 6}"))];

        string text = string.Join('\n', PageText.Paragraphs(pages));

        Assert.DoesNotContain("LANTERN", text, StringComparison.Ordinal);
        Assert.DoesNotContain("18", text, StringComparison.Ordinal);
        Assert.Equal(["1", "2", "3"], text.Split('\n').Where(l => l.Length == 1));
    }

    [Fact]
    public void The_number_at_the_top_of_a_chapter_is_not_a_page_number()
    {
        PageLine[][] pages = [.. Enumerable.Range(0, 18).Select(i =>
        {
            string line = (char)('A' + i) + Full[1..];
            return i % 3 == 0 ? Page(1, $"{(i / 3) + 1}", line, line) : Page(1, line, line, line);
        })];

        Assert.Equal(["1", "2", "3", "4", "5", "6"], PageText.Paragraphs(pages).Where(p => p.Length == 1));
    }

    [Fact]
    public void No_pages_give_no_text() => Assert.Equal("", string.Concat(Read([], [])));
}
