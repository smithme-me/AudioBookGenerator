using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Books;

/// <summary>Cuts the text of a book into chapters, and a chapter into passages.</summary>
public static partial class BookParts
{
    private const string Break = "\n\n";
    private const int LongestHeading = 80;

    /// <summary>Part of the id of a passage. A new version makes the model read all books again.</summary>
    private const string QuestionVersion = "2";

    /// <summary>A shorter part is a title page, a motto or a dedication.</summary>
    private const int FewestWords = 100;

    /// <summary>Numbers that are closer together are page numbers, not chapters.</summary>
    private const int WordsBetweenNumbers = 1000;

    /// <summary>
    /// A book without headings is one chapter. A part with very little text, such as a title page, goes into the next
    /// chapter.
    /// </summary>
    public static IReadOnlyList<ChapterText> Chapters(string text)
    {
        string[] paragraphs = Paragraphs(text);
        Dictionary<int, string> headings = Headings(paragraphs);
        var chapters = new List<ChapterText>();
        var titles = new List<string>();
        var content = new List<string>();
        int words = 0;
        int headingAt = 0;
        bool isContents = false;
        for (int i = 0; i < paragraphs.Length; i++)
        {
            if (!headings.TryGetValue(i, out string? title))
            {
                content.Add(paragraphs[i]);
                words += Prose.CountWords(paragraphs[i]);
                continue;
            }

            bool isSameKind = titles.Count > 0 && KindOf(titles[^1]) == KindOf(title);
            if (isSameKind && words < (isContents ? FewestWords : 1))
            {
                // "Chapter 1" and at once "Chapter 2": a line of the table of contents. A little text can follow its last line.
                isContents = true;
                titles.RemoveAt(titles.Count - 1);
                content.RemoveAt(headingAt);
            }
            else if (isSameKind || words >= FewestWords)
            {
                chapters.Add(Create(titles, content, "Start"));
                isContents = false;
                titles.Clear();
                content.Clear();
            }

            titles.Add(title);
            headingAt = content.Count;
            content.Add(title);
            words = 0;
        }

        if (words > 0)
        {
            chapters.Add(Create(titles, content, chapters.Count == 0 ? "Whole book" : "End"));
        }

        return chapters;
    }

    /// <summary>A passage ends at the end of a paragraph, and never goes into the next chapter.</summary>
    public static IReadOnlyList<Passage> Passages(IEnumerable<ChapterText> chapters, int mostWords)
    {
        var passages = new List<Passage>();
        foreach (ChapterText chapter in chapters)
        {
            var content = new List<string>();
            int words = 0;
            foreach (string paragraph in Paragraphs(chapter.Text).SelectMany(p => Shorten(p, mostWords)))
            {
                int more = Prose.CountWords(paragraph);
                if (content.Count > 0 && words + more > mostWords)
                {
                    passages.Add(Create(chapter, content));
                    content.Clear();
                    words = 0;
                }

                content.Add(paragraph);
                words += more;
            }

            if (content.Count > 0)
            {
                passages.Add(Create(chapter, content));
            }
        }

        return passages;
    }

    internal static string[] Paragraphs(string text) =>
        text.Split(Break, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

    /// <summary>The title at the position of each heading. Some books have only a number above a chapter.</summary>
    private static Dictionary<int, string> Headings(string[] paragraphs)
    {
        var headings = new Dictionary<int, string>();
        var numbers = new List<(int Position, int Number)>();
        for (int i = 0; i < paragraphs.Length; i++)
        {
            string paragraph = paragraphs[i];
            if (paragraph.Length <= LongestHeading && Heading().IsMatch(paragraph))
            {
                headings[i] = paragraph;
            }
            else if (NumberWords.Read(paragraph) is { } number && IsNext(number, numbers.Count == 0 ? 0 : numbers[^1].Number))
            {
                numbers.Add((i, number));
            }
        }

        bool hasChapters = headings.Values.Any(h => h.StartsWith("chapter", StringComparison.OrdinalIgnoreCase));
        bool areChapters = numbers.Count > 1 && paragraphs.Sum(Prose.CountWords) / numbers.Count >= WordsBetweenNumbers;
        if (areChapters && !hasChapters)
        {
            foreach ((int position, int number) in numbers)
            {
                headings[position] = $"Chapter {number}";
            }
        }

        return headings;
    }

    /// <summary>Scans can lose a number, so a small gap is allowed.</summary>
    private static bool IsNext(int number, int last) => number > last && number <= last + 3;

    /// <summary>"CHAPTER" for "Chapter 1: Home".</summary>
    private static string KindOf(string title) => string.Concat(title.TakeWhile(char.IsLetter)).ToUpperInvariant();

    private static ChapterText Create(List<string> titles, List<string> content, string fallbackTitle) =>
        new(titles.Count == 0 ? fallbackTitle : string.Join(" - ", titles), string.Join(Break, content));

    private static Passage Create(ChapterText chapter, IEnumerable<string> paragraphs) => Create(chapter, "", paragraphs);

    /// <summary>The same text about another character is another question.</summary>
    internal static Passage Create(ChapterText chapter, string about, IEnumerable<string> paragraphs)
    {
        string content = string.Join(Break, paragraphs);
        return new Passage(IdOf(about + content), chapter.Title, content);
    }

    internal static string IdOf(string text) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(QuestionVersion + text)))[..32];

    /// <summary>A file with no paragraphs is one long line, which no model can read in one question.</summary>
    internal static IEnumerable<string> Shorten(string paragraph, int mostWords)
    {
        string[] words = Prose.Words(paragraph);
        return words.Length <= mostWords ? [paragraph] : words.Chunk(mostWords).Select(c => string.Join(' ', c));
    }

    // The number, and then the end, a mark or a capital: "Part I" is a heading, and "Part of him" or "Part I liked" is not.
    [GeneratedRegex("""
        ^(?:
          (?i:chapter|part|book)\s+
          (?:\d+|[IVXLC]+|(?i:one|two|three|four|five|six|seven|eight|nine|ten|eleven|twelve|\w+teen|(?:twen|thir|for|fif)ty(?:[-\ ]\w+)?))
          |(?i:prologue|epilogue|interlude)
        )
        (?:\s*[:.\-–—].*|\s+\p{Lu}.*)?$
        """, RegexOptions.IgnorePatternWhitespace)]
    private static partial Regex Heading();
}
