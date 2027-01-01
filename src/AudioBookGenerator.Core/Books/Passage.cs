namespace AudioBookGenerator.Core.Books;

/// <summary>A part of a chapter that the text model reads in one question. The id comes from the text, so the same text is read only once.</summary>
public sealed record Passage(string Id, string Chapter, string Content);
