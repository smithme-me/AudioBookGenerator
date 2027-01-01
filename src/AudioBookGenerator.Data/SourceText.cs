namespace AudioBookGenerator.Data;

/// <summary>The plain text of a book file, with an empty line between two paragraphs.</summary>
public sealed record SourceText(string Title, string Text);
