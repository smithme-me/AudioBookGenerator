using System.Buffers.Binary;
using System.Text;
using AudioBookGenerator.Data.Books;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;

namespace AudioBookGenerator.Data.Tests;

/// <summary>ODT, MOBI and PDF files, made in memory.</summary>
public sealed class OtherFormatsTests : IDisposable
{
    private const string OdtStart = """
        <office:document-content xmlns:office="urn:oasis:names:tc:opendocument:xmlns:office:1.0"
          xmlns:text="urn:oasis:names:tc:opendocument:xmlns:text:1.0"><office:automatic-styles>no</office:automatic-styles><office:body>
        """;

    private readonly TemporaryFolder _folder = new();

    public void Dispose() => _folder.Dispose();

    private async Task<SourceText> ReadAsync(string name, byte[] content)
    {
        string path = _folder.PathOf(name);
        await File.WriteAllBytesAsync(path, content, TestContext.Current.CancellationToken);
        return await new BookReader().ReadAsync(path, TestContext.Current.CancellationToken);
    }

    private static byte[] Odt(string body) =>
        TestZip.Create(("content.xml", $"{OdtStart}<office:text>{body}</office:text></office:body></office:document-content>"));

    [Theory]
    [InlineData("<text:h>Chapter 1</text:h><text:p>One<text:s/>two<text:tab/>three</text:p>", "Chapter 1\n\nOne two three")]
    [InlineData("<text:p>a<text:line-break/>b<text:span>c</text:span></text:p>", "a\n\nbc")]
    [InlineData("<text:p>word<text:note><text:p>footnote</text:p></text:note>, end</text:p>", "word, end")]
    [InlineData("<text:tracked-changes><text:p>old</text:p></text:tracked-changes><text:p>new</text:p>", "new")]
    [InlineData("<text:p>a<text:p>box</text:p>b</text:p>", "a\n\nbox\n\nb")]
    [InlineData("<text:p>a<text:note/></text:p>", "a")]
    public async Task An_odt_gives_its_paragraphs(string body, string text) =>
        Assert.Equal(new SourceText("Salt Lantern", text), await ReadAsync("Salt Lantern.odt", Odt(body)));

    [Fact]
    public async Task A_document_that_is_no_text_is_refused()
    {
        byte[] table = TestZip.Create(("content.xml", OdtStart + "<office:spreadsheet/></office:body></office:document-content>"));

        await Assert.ThrowsAsync<DataException>(() => ReadAsync("a.odt", table));
        await Assert.ThrowsAsync<DataException>(() => ReadAsync("b.odt", TestZip.Create(("other.xml", "<a/>"))));
    }

    /// <summary>A Palm database with the header, the pieces of text and nothing else.</summary>
    private static byte[] Mobi(int compression, int protection, int format, int marks, params byte[][] pieces)
    {
        byte[] title = "Sailors\u2019 Lantern"u8.ToArray();
        byte[] header = new byte[260 + title.Length];
        title.CopyTo(header, 260);
        (int At, int Value)[] numbers = [(20, 232), (28, 65001), (36, format), (84, 260), (88, title.Length), (240, marks)];
        foreach ((int at, int value) in numbers)
        {
            BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(at), value);
        }

        BinaryPrimitives.WriteInt16BigEndian(header, (short)compression);
        BinaryPrimitives.WriteInt16BigEndian(header.AsSpan(8), (short)pieces.Length);
        BinaryPrimitives.WriteInt16BigEndian(header.AsSpan(12), (short)protection);
        byte[][] records = [header, .. pieces];
        byte[] start = new byte[78 + (records.Length * 8)];
        "BOOKMOBI"u8.CopyTo(start.AsSpan(60));
        BinaryPrimitives.WriteInt16BigEndian(start.AsSpan(76), (short)records.Length);
        int next = start.Length;
        for (int i = 0; i < records.Length; i++)
        {
            BinaryPrimitives.WriteInt32BigEndian(start.AsSpan(78 + (i * 8)), next);
            next += records[i].Length;
        }

        return [.. start, .. records.SelectMany(r => r)];
    }

    [Fact]
    public async Task A_mobi_without_compression_gives_its_title_and_its_text()
    {
        byte[] mobi = Mobi(1, 0, 6, 0, "<p>Chapter 1</p><mbp:pagebreak/>On"u8.ToArray(), "e <i>two</i>"u8.ToArray());

        Assert.Equal(new SourceText("Sailors\u2019 Lantern", "Chapter 1\n\nOne two"), await ReadAsync("a.mobi", mobi));
    }

    [Fact]
    public async Task A_compressed_mobi_repeats_its_earlier_text()
    {
        // "abc", then 6 letters from 3 back, then a space with "d", then 2 bytes as they are.
        byte[] piece = [(byte)'a', (byte)'b', (byte)'c', 0x80, (3 << 3) | 3, (byte)'d' ^ 0x80, 2, 0xC3, 0xA9];

        Assert.Equal("abcabcabc d\u00e9", (await ReadAsync("a.mobi", Mobi(2, 0, 6, 0, piece))).Text);
    }

    [Fact]
    public async Task The_marks_at_the_end_of_a_piece_are_no_text()
    {
        // A mark of 3 bytes with its size, and before it a cut letter with 1 more byte.
        byte[] piece = [.. "word"u8, (byte)'x', 1, (byte)'y', (byte)'z', 0x83];

        Assert.Equal("word", (await ReadAsync("a.mobi", Mobi(1, 0, 6, 3, piece))).Text);
    }

    [Theory]
    [InlineData(2, 1, 6, "copy protection")]
    [InlineData(17480, 0, 6, "EPUB")]
    [InlineData(2, 0, 8, "EPUB")]
    public async Task A_mobi_that_the_app_cannot_read_says_why(int compression, int protection, int format, string reason)
    {
        byte[] mobi = Mobi(compression, protection, format, 0, "text"u8.ToArray());

        DataException error = await Assert.ThrowsAsync<DataException>(() => ReadAsync("a.mobi", mobi));

        Assert.Contains(reason, error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_damaged_mobi_never_breaks_the_app()
    {
        byte[] mobi = Mobi(2, 0, 6, 3, [(byte)'a', 0x80, (9 << 3) | 3], [0xFF, 0xFF, 0xFF, 0xFF]);
        await Assert.ThrowsAsync<DataException>(() => ReadAsync("a.mobi", mobi));

        for (int length = 0; length < mobi.Length; length += 7)
        {
            await Assert.ThrowsAsync<DataException>(() => ReadAsync("a.mobi", mobi[..length]));
        }
    }

    private static byte[] Pdf(params (string Text, double X, double Y)[][] pages)
    {
        using var document = new PdfDocumentBuilder();
        PdfDocumentBuilder.AddedFont font = document.AddStandard14Font(Standard14Font.TimesRoman);
        foreach ((string Text, double X, double Y)[] lines in pages)
        {
            PdfPageBuilder page = document.AddPage(PageSize.A4);
            foreach ((string text, double x, double y) in lines)
            {
                page.AddText(text, 12, new PdfPoint(x, y), font);
            }
        }

        return document.Build();
    }

    [Fact]
    public async Task A_pdf_gives_whole_paragraphs_also_over_the_end_of_a_page()
    {
        byte[] pdf = Pdf(
            [
                ("Chapter 1", 60, 780), ("The first paragraph is long and has two lines of", 60, 740), ("words.", 60, 726),
                ("The second goes on and on and is not at its", 60, 700),
            ],
            [("end yet.", 60, 780)]);

        SourceText book = await ReadAsync("Stone Lantern.pdf", pdf);

        Assert.Equal("Stone Lantern", book.Title);
        Assert.Equal(
            ["Chapter 1", "The first paragraph is long and has two lines of words.", "The second goes on and on and is not at its end yet."],
            book.Text.Split("\n\n"));
    }

    [Theory]
    [InlineData("a.pdf", "%PDF-1.4 and nothing more")]
    [InlineData("b.pdf", "")]
    [InlineData("a.odt", "not a zip")]
    [InlineData("a.mobi", "not a book")]
    public async Task A_damaged_file_gives_a_message(string name, string content) =>
        await Assert.ThrowsAsync<DataException>(() => ReadAsync(name, Encoding.UTF8.GetBytes(content)));

    [Fact]
    public async Task A_pdf_with_only_pictures_says_that_it_has_no_text()
    {
        DataException error = await Assert.ThrowsAsync<DataException>(() => ReadAsync("scan.pdf", Pdf([], [])));

        Assert.Contains("scan", error.Message, StringComparison.Ordinal);
    }
}
