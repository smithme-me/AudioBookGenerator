using System.Text;
using AudioBookGenerator.Data.Books;

namespace AudioBookGenerator.Data.Tests;

public sealed class BookReaderTests : IDisposable
{
    private const string Container = """
        <container xmlns="urn:oasis:names:tc:opendocument:xmlns:container">
          <rootfiles><rootfile full-path="OEBPS/book.opf"/></rootfiles>
        </container>
        """;

    private const string Package = """
        <!DOCTYPE package>
        <package xmlns="http://www.idpf.org/2007/opf" xmlns:dc="http://purl.org/dc/elements/1.1/">
          <metadata><dc:title>Stone Lantern</dc:title></metadata>
          <manifest><item id="b" href="two.xhtml"/><item id="a" href="text/one%20a.xhtml"/><item id="c" href="unused.xhtml"/></manifest>
          <spine><itemref idref="a"/><itemref idref="b"/><itemref idref="none"/></spine>
        </package>
        """;

    private readonly TemporaryFolder _folder = new();

    public void Dispose() => _folder.Dispose();

    private async Task<SourceText> ReadAsync(string name, byte[] content)
    {
        string path = _folder.PathOf(name);
        await File.WriteAllBytesAsync(path, content, TestContext.Current.CancellationToken);
        return await new BookReader().ReadAsync(path, TestContext.Current.CancellationToken);
    }

    private Task<SourceText> ReadAsync(string name, string content) => ReadAsync(name, Encoding.UTF8.GetBytes(content));

    [Theory]
    [InlineData("film.mkv")]
    [InlineData("no type")]
    [InlineData("folder.txt.")]
    public async Task A_file_of_another_type_is_refused_before_the_read(string name)
    {
        // There is no such file, so a read gives another message.
        DataException error = await Assert.ThrowsAsync<DataException>(() =>
            new BookReader().ReadAsync(_folder.PathOf(name), TestContext.Current.CancellationToken));

        Assert.StartsWith("The app reads EPUB", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_folder_with_the_name_of_a_book_gives_a_message()
    {
        string path = _folder.PathOf("folder.TXT");
        Directory.CreateDirectory(path);

        DataException error = await Assert.ThrowsAsync<DataException>(() => new BookReader().ReadAsync(path, TestContext.Current.CancellationToken));

        Assert.StartsWith("The book could not be read", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_text_file_with_a_line_for_each_paragraph_keeps_its_paragraphs()
    {
        string longLine = new('x', 200);

        SourceText book = await ReadAsync("Stone Lantern.txt", $"Chapter 1\r\n{longLine}\r\nEnd.\r\n");

        Assert.Equal(new SourceText("Stone Lantern", $"Chapter 1\n\n{longLine}\n\nEnd."), book);
    }

    [Fact]
    public async Task A_text_file_with_fixed_line_ends_gets_whole_paragraphs()
    {
        SourceText book = await ReadAsync("a.txt", "The first\nparagraph.\n\nThe second\nparagraph.\n");

        Assert.Equal("The first paragraph.\n\nThe second paragraph.", book.Text);
    }

    [Fact]
    public async Task An_old_Windows_file_keeps_its_quotes()
    {
        SourceText book = await ReadAsync("a.txt", [0x93, (byte)'H', (byte)'i', 0x94]);

        Assert.Equal("\u201cHi\u201d", book.Text);
    }

    [Fact]
    public async Task A_byte_order_mark_gives_the_encoding()
    {
        SourceText book = await ReadAsync("a.txt", [.. Encoding.Unicode.GetPreamble(), .. Encoding.Unicode.GetBytes("Déjà vu")]);

        Assert.Equal("Déjà vu", book.Text);
    }

    [Theory]
    [InlineData("<p>One\r\ntwo</p><p>Three<br/>four</p>", "One two\n\nThree\n\nfour")]
    [InlineData("<title>T</title><style>p { x }</style><p>Text</p><script>if (a < b) { }</script>", "Text")]
    [InlineData("<p>Tom &amp; Jerry&#8217;s</p>", "Tom & Jerry\u2019s")]
    [InlineData("<!-- <p>no</p> --><p>yes</p>", "yes")]
    [InlineData("<p>a <i>b</i> c</p>", "a b c")]
    [InlineData("<p>no end <b", "no end")]
    [InlineData("text <!-- never closed", "text")]
    [InlineData("a &lt;p&gt; b", "a <p> b")]
    public async Task Html_becomes_paragraphs(string html, string text) => Assert.Equal(text, (await ReadAsync("a.html", html)).Text);

    [Fact]
    public async Task An_epub_has_its_title_and_its_pages_in_the_order_of_the_spine()
    {
        byte[] epub = TestZip.Create(
            ("META-INF/container.xml", Container), ("OEBPS/book.opf", Package), ("OEBPS/two.xhtml", "<p>Second</p>"),
            ("OEBPS/text/one a.xhtml", "<p>First</p>"), ("OEBPS/unused.xhtml", "<p>Unused</p>"));

        SourceText book = await ReadAsync("file.epub", epub);

        Assert.Equal(new SourceText("Stone Lantern", "First\n\nSecond"), book);
    }

    [Fact]
    public async Task An_epub_without_one_of_its_pages_says_which()
    {
        byte[] epub = TestZip.Create(("META-INF/container.xml", Container), ("OEBPS/book.opf", Package), ("OEBPS/two.xhtml", "<p>Second</p>"));

        DataException ex = await Assert.ThrowsAsync<DataException>(() => ReadAsync("file.epub", epub));

        Assert.Contains("one a.xhtml", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task An_epub_with_too_much_text_is_refused()
    {
        byte[] epub = TestZip.Create(("META-INF/container.xml", new string(' ', 65 * 1024 * 1024)));

        DataException ex = await Assert.ThrowsAsync<DataException>(() => ReadAsync("large.epub", epub));

        Assert.Contains("too large", ex.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("a.epub", "not a zip")]
    [InlineData("a.txt", "  \n \n")]
    [InlineData("a.docx", "PK")]
    public async Task A_file_without_a_readable_text_gives_a_message(string name, string content) =>
        await Assert.ThrowsAsync<DataException>(() => ReadAsync(name, content));

    [Fact]
    public async Task A_missing_file_gives_a_message() => await Assert.ThrowsAsync<DataException>(() =>
        new BookReader().ReadAsync(_folder.PathOf("no.txt"), TestContext.Current.CancellationToken));
}
