namespace AudioBookGenerator.Data;

/// <summary>A chapter of a book in the project. Titles are unique in a book, because the store numbers a repeated one.</summary>
public sealed record ChapterRef(string Book, string Chapter);
