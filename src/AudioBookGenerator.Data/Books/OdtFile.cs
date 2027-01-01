using System.Text;
using System.Xml;

namespace AudioBookGenerator.Data.Books;

/// <summary>
/// The text of an OpenDocument file. The title is the name of the file: the title inside is often the first line of an
/// old template.
/// </summary>
internal static class OdtFile
{
    private const string OfficeSpace = "urn:oasis:names:tc:opendocument:xmlns:office:1.0";

    private static readonly HashSet<string> s_breaks = new(StringComparer.Ordinal) { "p", "h", "line-break" };
    private static readonly HashSet<string> s_spaces = new(StringComparer.Ordinal) { "s", "tab" };

    /// <summary>Deleted text, footnotes, comments and the descriptions of pictures.</summary>
    private static readonly HashSet<string> s_hidden = new(StringComparer.Ordinal) { "tracked-changes", "note", "annotation", "title", "desc" };

    public static SourceText Read(byte[] content, string title)
    {
        using var zip = new ZipParts(content);
        using XmlReader reader = zip.OpenXml("content.xml");
        return reader.ReadToFollowing("text", OfficeSpace)
            ? new SourceText(title, Paragraphs.Join(ReadBody(reader).Split('\n')))
            : throw new InvalidDataException("it is not a text document");
    }

    private static string ReadBody(XmlReader reader)
    {
        var text = new StringBuilder();
        bool isInside = reader.Read();
        while (isInside)
        {
            if (reader.NodeType == XmlNodeType.Element && s_hidden.Contains(reader.LocalName))
            {
                reader.Skip();
                isInside = !reader.EOF;
                continue;
            }

            // The end of a paragraph is a break too: text can follow a text box that is inside the paragraph.
            text.Append(reader.NodeType switch
            {
                XmlNodeType.Element or XmlNodeType.EndElement when s_breaks.Contains(reader.LocalName) => "\n",
                XmlNodeType.Element when s_spaces.Contains(reader.LocalName) => " ",
                XmlNodeType.Text or XmlNodeType.CDATA or XmlNodeType.SignificantWhitespace or XmlNodeType.Whitespace =>
                    reader.Value.ReplaceLineEndings(" "),
                _ => "",
            });
            isInside = reader.Read();
        }

        return text.ToString();
    }
}
