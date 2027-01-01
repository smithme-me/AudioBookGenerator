namespace AudioBookGenerator.Data.Books;

/// <summary>Finds the paragraphs of printed pages, which have only lines at positions.</summary>
internal sealed class PageText
{
    private const double WideGap = 1.3;
    private const double Indent = 0.8;
    private const double Most = 0.9;

    /// <summary>A line of less than this part of the width is a heading or an end, also without a mark.</summary>
    private const double HalfLine = 0.6;

    /// <summary>Two sizes of the same text differ a little in a scan.</summary>
    private const double OtherSize = 1.15;

    private const string EndMarks = ".!?:\u2026\u2014\u201d\u2019\"')*";
    private const string Quotes = "\u201c\u2018\u201d\u2019\"'";

    private readonly IReadOnlyList<IReadOnlyList<PageLine>> _pages;
    private readonly HashSet<string> _words;
    private readonly double _leading;
    private readonly double _width;
    private readonly bool _hasSpaces;

    private PageText(IReadOnlyList<IReadOnlyList<PageLine>> pages)
    {
        // The size of a letter is the unit: some files change the scale of the page after a few chapters.
        _pages = [.. RunningLines.Remove(pages).Select(Scale)];
        _words = new HashSet<string>(_pages.SelectMany(p => p).SelectMany(l => l.Text.Split(' ')), StringComparer.OrdinalIgnoreCase);
        _leading = At(_pages.SelectMany(p => p.Zip(p.Skip(1), (a, b) => a.Baseline - b.Baseline)), 0.5);

        // Nearly the longest line: one line in a hundred can go over the margin.
        _width = At(_pages.SelectMany(p => p.Select(l => WidthOf(l, p))), 0.99);
        _hasSpaces = AreWrapsMarked();
    }

    public static IReadOnlyList<string> Paragraphs(IReadOnlyList<IReadOnlyList<PageLine>> pages) => new PageText(pages).Join();

    private List<string> Join()
    {
        var paragraphs = new List<string>();
        string text = "";
        PageLine? last = null;
        foreach (PageLine line in _pages.SelectMany(FromMargin))
        {
            if (last is not null && IsNew(last, line))
            {
                paragraphs.Add(text);
                text = "";
            }

            text = text.Length == 0 ? line.Text : Append(text, line.Text);
            last = line;
        }

        paragraphs.Add(text);
        return paragraphs;
    }

    private bool IsNew(PageLine last, PageLine line)
    {
        bool isWrapped = last.HasSpace || last.Text[^1] == '-';
        bool isEnd = _hasSpaces ? !isWrapped : IsShort(last, line);
        return isEnd || HasNewLook(last, line) || StartsAnew(last, line);
    }

    private bool HasNewLook(PageLine last, PageLine line)
    {
        bool isWide = last.Baseline - line.Baseline > _leading * WideGap;
        bool isOtherSize = Math.Max(last.Size, line.Size) > Math.Min(last.Size, line.Size) * OtherSize;
        bool isIndented = line.Left - last.Left > Indent;
        return isWide || isOtherSize || isIndented;
    }

    /// <summary>Two quotes with nothing between them have two speakers. A number at the top of a page starts a chapter.</summary>
    private static bool StartsAnew(PageLine last, PageLine line)
    {
        bool isChapter = line.Baseline > last.Baseline && line.Text.All(char.IsAsciiDigit);
        bool areQuotes = Quotes.Contains(last.Text[^1], StringComparison.Ordinal) && Quotes.Contains(line.Text[0], StringComparison.Ordinal);
        return isChapter || areQuotes;
    }

    /// <summary>The next word had space at the end of the last line, so the line ended before its time.</summary>
    private bool IsShort(PageLine last, PageLine line)
    {
        if (last.Right + line.FirstWord >= _width || char.IsLower(line.Text[0]))
        {
            return false;
        }

        return last.Right < _width * HalfLine || EndMarks.Contains(last.Text[^1], StringComparison.Ordinal);
    }

    /// <summary>A mark at the end of a line cuts a word, or belongs to it. The rest of the book tells which one.</summary>
    private string Append(string text, string next)
    {
        if (text.EndsWith('\u00AD'))
        {
            return text[..^1] + next;
        }

        bool isAfterLetter = text.Length > 1 && char.IsLetter(text[^2]);
        bool isCut = text[^1] == '-' && isAfterLetter && char.IsLower(next[0]);
        if (!isCut)
        {
            return $"{text} {next}";
        }

        string first = text[(text.LastIndexOf(' ') + 1)..^1];
        string second = string.Concat(next.TakeWhile(char.IsLetter));
        return _words.Contains($"{first}-{second}") && !_words.Contains(first + second) ? text + next : text[..^1] + next;
    }

    /// <summary>True when nearly all full lines end with a space, and most short lines do not.</summary>
    private bool AreWrapsMarked()
    {
        PageLine[] full = [.. _pages.SelectMany(p => p.Where(l => WidthOf(l, p) > _width * Most))];
        PageLine[] few = [.. _pages.SelectMany(p => p.Where(l => WidthOf(l, p) < _width * HalfLine))];
        return full.Count(l => l.HasSpace) > full.Length * Most && few.Count(l => l.HasSpace) < few.Length / 2;
    }

    /// <summary>The pages of a printed book have two margins, so a line is measured from the margin of its page.</summary>
    private static IEnumerable<PageLine> FromMargin(IReadOnlyList<PageLine> page)
    {
        double margin = MarginOf(page);
        return page.Select(l => l with { Left = l.Left - margin, Right = l.Right - margin });
    }

    private static double WidthOf(PageLine line, IReadOnlyList<PageLine> page) => line.Right - MarginOf(page);

    private static double MarginOf(IReadOnlyList<PageLine> page) =>
        page.GroupBy(l => Math.Round(l.Left, 1)).OrderByDescending(g => g.Count()).ThenBy(g => g.Key).First().Key;

    private static IReadOnlyList<PageLine> Scale(IReadOnlyList<PageLine> page)
    {
        double unit = page.GroupBy(l => l.Size).MaxBy(g => g.Sum(l => l.Text.Length))?.Key ?? 1;
        return unit > 0 ? [.. page.Select(l => l.Scale(unit))] : page;
    }

    private static double At(IEnumerable<double> values, double part)
    {
        double[] inOrder = [.. values.Order()];
        return inOrder.Length == 0 ? 0 : inOrder[(int)Math.Ceiling((inOrder.Length - 1) * part)];
    }
}
