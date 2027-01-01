namespace AudioBookGenerator.Data;

/// <summary>A chapter that a character tells.</summary>
/// <param name="Chapter">The chapter.</param>
/// <param name="Persona">Null for the persona that the character has in the chapter.</param>
public sealed record Narration(ChapterRef Chapter, string? Persona);
