using AudioBookGenerator.Core.Audiobooks;

namespace AudioBookGenerator.Core.Tests;

public sealed class DialogueTests
{
    private static string[] Show(string text) =>
        [.. Dialogue.Split(text).Select(p => (p.IsSpeech ? "S:" : "N:") + p.Text + (p.EndsParagraph ? "|" : ""))];

    [Theory]
    [InlineData("\u201cHow can I help?\u201d Malin asked. \u201cSpeak.\u201d")]
    [InlineData("\"How can I help?\" Malin asked. \"Speak.\"")]
    [InlineData("\u2018How can I help?\u2019 Malin asked. \u2018Speak.\u2019")]
    public void Each_kind_of_quotation_mark_cuts_the_text(string text) =>
        Assert.Equal(["S:How can I help?", "N:Malin asked.", "S:Speak.|"], Show(text));

    [Theory]
    [InlineData("'I don't know,' he said. 'Runnin' away?'", "S:I don't know,", "N:he said.", "S:Runnin' away?|")]
    [InlineData("The scouts' hall. 'No' was all.", "N:The scouts' hall.", "S:No", "N:was all.|")]
    [InlineData("'They call me \"Flint\" here.'", "S:They call me \"Flint\" here.|")]
    [InlineData("\u2018A \u201cword\u201d here.\u2019 He left. \u2018Go.\u2019", "S:A \u201cword\u201d here.", "N:He left.", "S:Go.|")]
    public void Single_marks_also_start_and_end_quotes(string text, params string[] parts) => Assert.Equal(parts, Show(text));

    [Fact]
    public void An_apostrophe_does_not_end_a_quote_in_single_marks() =>
        Assert.Equal(["S:I don\u2019t know the scouts\u2019 law.|"], Show("\u2018I don\u2019t know the scouts\u2019 law.\u2019"));

    [Fact]
    public void A_speech_of_more_than_one_paragraph_has_no_end_mark_before_the_last() =>
        Assert.Equal(["S:First.|", "S:Second.|", "N:He left.|"], Show("\u201cFirst.\n\n\u201cSecond.\u201d\n\nHe left."));

    [Fact]
    public void A_quote_inside_a_quote_belongs_to_its_speaker() =>
        Assert.Equal(["S:He said \u2018no\u2019 to me.|"], Show("\u201cHe said \u2018no\u2019 to me.\u201d"));

    [Theory]
    [InlineData("* * *")]
    [InlineData("")]
    [InlineData("\u201c\u201d")]
    [InlineData("\u2014")]
    public void A_text_without_words_has_no_parts(string text) => Assert.Empty(Dialogue.Split(text));

    [Fact]
    public void The_last_part_ends_the_paragraph_also_before_a_mark_without_words() =>
        Assert.Equal(["S:Go!|", "N:He went.|"], Show("\u201cGo!\u201d \u2014\n\n* * *\n\nHe\nwent."));

    [Theory]
    [InlineData("One. Two. Three.", 10, "One. Two.|Three.")]
    [InlineData("One two three four", 9, "One two|three|four")]
    [InlineData("One, two three four", 10, "One,|two three|four")]
    [InlineData("Abcdefghij", 4, "Abcd|efgh|ij")]
    [InlineData("He is 3.5 m tall", 50, "He is 3.5 m tall")]
    [InlineData("", 10, "")]
    public void A_long_line_is_cut_at_the_best_place(string text, int most, string pieces) =>
        Assert.Equal(pieces, string.Join('|', Sentences.Cut(text, most)));
}
