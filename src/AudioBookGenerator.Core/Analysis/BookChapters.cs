using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Analysis;

/// <summary>A book, and those of its chapters that a job is about.</summary>
public sealed record BookChapters(Book Book, IReadOnlyList<ChapterText> Chapters);
