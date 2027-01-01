using System.Globalization;

namespace AudioBookGenerator.Data.Books;

/// <summary>Removes the titles and the page numbers that the pages have at their top or their end.</summary>
internal static class RunningLines
{
    /// <summary>A line of the story is not at the same end of so many pages.</summary>
    private const int Fewest = 5;

    public static IReadOnlyList<IReadOnlyList<PageLine>> Remove(IReadOnlyList<IReadOnlyList<PageLine>> pages)
    {
        HashSet<string> tops = Repeated(pages.Select((p, i) => p.Count == 0 ? "" : KeyOf(p[0], i)));
        HashSet<string> ends = Repeated(pages.Select((p, i) => p.Count == 0 ? "" : KeyOf(p[^1], i)));
        return [.. pages.Select(Clean).Where(p => p.Count > 0)];

        IReadOnlyList<PageLine> Clean(IReadOnlyList<PageLine> page, int index)
        {
            int start = page.Count > 0 && tops.Contains(KeyOf(page[0], index)) ? 1 : 0;
            int end = page.Count > start && ends.Contains(KeyOf(page[^1], index)) ? page.Count - 1 : page.Count;
            return [.. page.Take(start..end)];
        }
    }

    private static HashSet<string> Repeated(IEnumerable<string> keys) =>
        [.. keys.GroupBy(k => k, StringComparer.Ordinal).Where(g => g.Key.Length > 0 && g.Count() >= Fewest).Select(g => g.Key)];

    /// <summary>
    /// The same for a title with another page number. A number alone counts from its page, so that the number of a chapter is
    /// not a page number.
    /// </summary>
    private static string KeyOf(PageLine line, int page)
    {
        if (int.TryParse(line.Text, NumberStyles.None, CultureInfo.InvariantCulture, out int number))
        {
            return (number - page).ToString(CultureInfo.InvariantCulture);
        }

        return string.Concat(line.Text.Where(c => !char.IsAsciiDigit(c))).Trim();
    }
}
