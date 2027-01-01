namespace AudioBookGenerator.ViewModels.Audiobooks;

/// <summary>What a row of the graph stands for.</summary>
/// <param name="IsChapter">True for a chapter, which has a point on the path.</param>
/// <param name="HasChapters">Also true for a closed book, which stands for its chapters. False for an open one.</param>
/// <param name="Teller">The line of the narrator, at the end of a closed book; null when that line is hidden.</param>
internal sealed record GraphPlace(bool IsChapter, bool HasChapters, int? Teller);
