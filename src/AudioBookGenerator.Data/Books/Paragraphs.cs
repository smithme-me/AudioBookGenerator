namespace AudioBookGenerator.Data.Books;

/// <summary>The one text form that the rest of the app reads: a line for each paragraph, with an empty line between them.</summary>
internal static class Paragraphs
{
    // Text files with fixed line ends use 65 to 80 characters; a file with a line for each paragraph has much longer lines.
    private const int LongestWrappedLine = 100;

    public static string Join(IEnumerable<string> paragraphs) => string.Join("\n\n", paragraphs.Select(OneLine).Where(p => p.Length > 0));

    /// <summary>Joins the lines of a paragraph when the file has fixed line ends and empty lines between the paragraphs.</summary>
    public static string FromPlainText(string text)
    {
        string[] lines = text.ReplaceLineEndings("\n").Split('\n');
        bool isWrapped = lines.All(l => l.Length <= LongestWrappedLine) && lines.Any(string.IsNullOrWhiteSpace);
        return Join(isWrapped ? Blocks(lines) : lines);
    }

    private static IEnumerable<string> Blocks(IReadOnlyList<string> lines)
    {
        var block = new List<string>();
        foreach (string line in lines)
        {
            if (!string.IsNullOrWhiteSpace(line))
            {
                block.Add(line);
                continue;
            }

            yield return string.Join(' ', block);
            block.Clear();
        }

        yield return string.Join(' ', block);
    }

    private static string OneLine(string text) => string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}
