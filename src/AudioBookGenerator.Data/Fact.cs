namespace AudioBookGenerator.Data;

/// <summary>Something that a book says about a character, with the words that prove it and the chapter that has them.</summary>
public sealed record Fact(CharacterField Field, string Value, string Quote, ChapterRef Chapter);
