using System.Net;
using System.Text;

namespace AudioBookGenerator.Data.Books;

/// <summary>The text of an HTML page, one paragraph for each block. A plain scan, so a broken page costs no more time than a good one.</summary>
internal static class HtmlText
{
    private static readonly HashSet<string> s_blocks = new(StringComparer.OrdinalIgnoreCase)
    {
        "address", "article", "aside", "blockquote", "body", "br", "center", "dd", "div", "dt", "figcaption", "footer", "h1", "h2", "h3", "h4",
        "h5", "h6", "header", "hr", "li", "mbp", "ol", "p", "pre", "section", "table", "td", "th", "tr", "ul",
    };

    private static readonly HashSet<string> s_hidden = new(StringComparer.OrdinalIgnoreCase) { "script", "style", "title" };

    public static string Convert(string html)
    {
        var text = new StringBuilder(html.Length);
        int at = 0;
        while (at < html.Length)
        {
            int open = html.IndexOf('<', at);
            int end = open < 0 ? html.Length : open;

            // A line break of the source is only a space in HTML; a block starts the new line.
            text.Append(html[at..end].ReplaceLineEndings(" "));
            at = open < 0 ? end : ReadTag(html, open, text);
        }

        return Paragraphs.Join(text.ToString().Split('\n').Select(WebUtility.HtmlDecode).OfType<string>());
    }

    /// <summary>The position after the tag, and after its content when that is not text of the page.</summary>
    private static int ReadTag(string html, int open, StringBuilder text)
    {
        if (html.AsSpan(open).StartsWith("<!--", StringComparison.Ordinal))
        {
            return After(html, "-->", open);
        }

        bool closes = html.AsSpan(open).StartsWith("</", StringComparison.Ordinal);
        int nameStart = open + (closes ? 2 : 1);
        int nameEnd = nameStart;
        while (nameEnd < html.Length && char.IsAsciiLetterOrDigit(html[nameEnd]))
        {
            nameEnd++;
        }

        string name = html[nameStart..nameEnd];
        if (s_blocks.Contains(name))
        {
            text.Append('\n');
        }

        int end = After(html, ">", nameEnd);
        bool hides = !closes && s_hidden.Contains(name);
        return hides ? After(html, ">", After(html, "</" + name, end)) : end;
    }

    private static int After(string html, string term, int from)
    {
        int found = html.IndexOf(term, from, StringComparison.OrdinalIgnoreCase);
        return found < 0 ? html.Length : found + term.Length;
    }
}
