using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Books;

/// <summary>A chapter file as the pages show it.</summary>
public sealed record Chapter(ChapterText Text, int Words)
{
    public static Chapter From(ChapterText text) => new(text, Prose.CountWords(text.Text));
}
