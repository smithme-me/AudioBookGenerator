using System.Text;
using System.Xml;

namespace AudioBookGenerator.Data.Books;

internal sealed class BookReader : IBookReader
{
    // Text only: a long novel has about 3 MB. More than this is a damaged file or a zip bomb.
    public const long LargestText = 64 * 1024 * 1024;

    public IReadOnlyList<string> Extensions { get; } = ["epub", "pdf", "mobi", "odt", "txt", "html", "htm"];

    /// <summary>The encoding of old files, which do not say it.</summary>
    public static Encoding Windows { get; } = CodePagesEncodingProvider.Instance.GetEncoding(1252) ?? Encoding.Latin1;

    public async Task<SourceText> ReadAsync(string path, CancellationToken cancellationToken)
    {
        string title = Path.GetFileNameWithoutExtension(path);
        string type = Path.GetExtension(path).TrimStart('.').ToUpperInvariant();
        if (!Extensions.Contains(type, StringComparer.OrdinalIgnoreCase))
        {
            // Before the read: a dropped file can be a film of some GB.
            throw NotABook();
        }

        try
        {
            byte[] content = await File.ReadAllBytesAsync(path, cancellationToken);
            SourceText book = await Task.Run(() => Parse(type, content, title, cancellationToken), cancellationToken);
            return book.Text.Length > 0
                ? book
                : throw new DataException("The book has no text. It can be a scan with pictures only.", innerException: null);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or XmlException)
        {
            throw new DataException($"The book could not be read: {ex.Message}", ex);
        }
    }

    private static SourceText Parse(string type, byte[] content, string title, CancellationToken cancellationToken) => type switch
    {
        "EPUB" => EpubFile.Read(content, title),
        "PDF" => PdfFile.Read(content, title, cancellationToken),
        "MOBI" => MobiFile.Read(content, title),
        "ODT" => OdtFile.Read(content, title),
        "HTML" or "HTM" => new SourceText(title, HtmlText.Convert(Decode(content))),
        "TXT" => new SourceText(title, Paragraphs.FromPlainText(Decode(content))),
        _ => throw NotABook(),
    };

    private static DataException NotABook() => new("The app reads EPUB, PDF, MOBI, ODT, TXT and HTML files.", innerException: null);

    /// <summary>UTF-8 or the encoding of the byte order mark; else Windows-1252, which older scans have.</summary>
    private static string Decode(byte[] content)
    {
        try
        {
            return ReadAll(content, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true));
        }
        catch (DecoderFallbackException)
        {
            return ReadAll(content, Windows);
        }
    }

    private static string ReadAll(byte[] content, Encoding encoding)
    {
        using var reader = new StreamReader(new MemoryStream(content), encoding, detectEncodingFromByteOrderMarks: true);
        return reader.ReadToEnd();
    }
}
