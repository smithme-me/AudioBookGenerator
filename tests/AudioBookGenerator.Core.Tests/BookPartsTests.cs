using AudioBookGenerator.Core.Books;
using AudioBookGenerator.Data;
using AudioBookGenerator.Tests;

namespace AudioBookGenerator.Core.Tests;

public sealed class BookPartsTests
{
    private static string[] TitlesOf(params string[] paragraphs) =>
        [.. BookParts.Chapters(string.Join("\n\n", paragraphs)).Select(c => c.Title)];

    private static string Long => SampleBook.Words(150);

    [Fact]
    public void Each_heading_starts_a_chapter_that_keeps_its_heading()
    {
        IReadOnlyList<ChapterText> chapters = BookParts.Chapters($"Chapter 1\n\n{Long}\n\nCHAPTER TWO: Home\n\n{Long}");

        Assert.Equal([new("Chapter 1", $"Chapter 1\n\n{Long}"), new("CHAPTER TWO: Home", $"CHAPTER TWO: Home\n\n{Long}")], chapters);
    }

    [Theory]
    [InlineData("Part of him wanted to go home.")]
    [InlineData("Part I liked best")]
    [InlineData("Book him a room")]
    [InlineData("Chapter and verse")]
    [InlineData("chapter one was the part that he had read so often that he knew each word of it by heart")]
    public void A_sentence_is_not_a_heading(string sentence) => Assert.Equal(["Chapter 1"], TitlesOf("Chapter 1", Long, sentence, Long));

    [Fact]
    public void A_part_title_joins_the_chapter_after_it() =>
        Assert.Equal(["PART ONE: EMBERS - Chapter 1", "Chapter 2"], TitlesOf("PART ONE: EMBERS", "Chapter 1", Long, "Chapter 2", Long));

    [Fact]
    public void The_lines_of_a_table_of_contents_are_not_chapters() =>
        Assert.Equal(["Chapter 1", "Chapter 2"], TitlesOf("Chapter 1", "Chapter 2", "Chapter 1", Long, "Chapter 2", Long));

    [Fact]
    public void A_little_text_after_a_table_of_contents_goes_into_the_first_chapter()
    {
        ChapterText chapter = BookParts.Chapters($"Chapter 1\n\nChapter 2\n\nAbout the author\n\nChapter 1\n\n{Long}")[0];

        Assert.Equal(new ChapterText("Chapter 1", $"About the author\n\nChapter 1\n\n{Long}"), chapter);
    }

    [Fact]
    public void A_very_short_chapter_is_a_chapter() =>
        Assert.Equal(["Chapter 1", "Chapter 2", "Chapter 3"], TitlesOf("Chapter 1", Long, "Chapter 2", "The rain had come.", "Chapter 3", Long));

    [Fact]
    public void Text_before_the_first_heading_is_a_part_of_its_own() =>
        Assert.Equal(["Start", "Chapter 1"], TitlesOf(Long, "Chapter 1", Long));

    [Fact]
    public void A_book_without_headings_is_one_chapter() => Assert.Equal(["Whole book"], TitlesOf(Long, Long));

    [Fact]
    public void A_text_without_words_has_no_chapters() => Assert.Empty(BookParts.Chapters(" \n\n "));

    [Fact]
    public void Numbers_far_apart_are_chapters_and_one_can_be_lost_in_a_scan()
    {
        string chapter = SampleBook.Words(1500);

        Assert.Equal(["Chapter 1", "Chapter 3", "Chapter 4"], TitlesOf("1", chapter, "3.", chapter, "4", chapter));
    }

    [Fact]
    public void A_number_can_be_a_word()
    {
        string chapter = SampleBook.Words(1500);
        string[] words = ["ONE", "Two", "Four", "SEVEN", "Ten", "THIRTEEN", "Sixteen", "Nineteen", "Twenty", "TWENTY-ONE", "Twenty Two"];
        string[] paragraphs = [.. words.SelectMany(w => new[] { w, chapter })];

        int[] numbers = [1, 2, 4, 7, 10, 13, 16, 19, 20, 21, 22];
        Assert.Equal(numbers.Select(n => $"Chapter {n}"), TitlesOf(paragraphs));
    }

    [Theory]
    [InlineData("Zero")]
    [InlineData("Twenty-ten")]
    [InlineData("One day")]
    [InlineData("Some one")]
    [InlineData("-")]
    public void Other_short_lines_are_no_numbers(string line)
    {
        string chapter = SampleBook.Words(1500);

        Assert.Equal(["Whole book"], TitlesOf(line, chapter, line, chapter));
    }

    [Fact]
    public void Numbers_close_together_are_page_numbers() => Assert.Equal(["Whole book"], TitlesOf("1", Long, "2", Long, "3", Long));

    [Fact]
    public void No_word_of_the_book_is_lost()
    {
        string[] paragraphs = ["A motto", "Prologue", Long, "Chapter 1", "short", "Chapter 2", Long, "Epilogue", "The end"];

        string text = string.Join("\n\n", BookParts.Chapters(string.Join("\n\n", paragraphs)).Select(c => c.Text));

        Assert.Equal(string.Join("\n\n", paragraphs), text);
    }

    [Fact]
    public void A_passage_ends_at_a_paragraph_and_stays_in_its_chapter()
    {
        ChapterText[] chapters = [new("One", "a b c\n\nd e\n\nf g"), new("Two", "h")];

        IReadOnlyList<Passage> passages = BookParts.Passages(chapters, 5);

        Assert.Equal([("One", "a b c\n\nd e"), ("One", "f g"), ("Two", "h")], passages.Select(p => (p.Chapter, p.Content)));
    }

    [Fact]
    public void A_very_long_paragraph_is_cut() =>
        Assert.Equal(["a b", "c d", "e"], BookParts.Passages([new("One", "a b c d e")], 2).Select(p => p.Content));

    [Fact]
    public void The_id_of_a_passage_changes_only_with_its_text()
    {
        static string IdOf(string title, string text) => BookParts.Passages([new(title, text)], 10)[0].Id;

        Assert.Equal(IdOf("One", "text"), IdOf("Two", "text"));
        Assert.NotEqual(IdOf("One", "text"), IdOf("One", "other"));
    }
}
