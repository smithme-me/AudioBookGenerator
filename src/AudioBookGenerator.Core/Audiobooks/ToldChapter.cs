using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Audiobooks;

/// <summary>A chapter with its narrator.</summary>
/// <param name="Chapter">The chapter.</param>
/// <param name="Words">Its text in the form that <see cref="Analysis.Quotes.Normalize"/> gives.</param>
/// <param name="Teller">Who tells it.</param>
public sealed record ToldChapter(ChapterRef Chapter, string Words, Narrator Teller);
