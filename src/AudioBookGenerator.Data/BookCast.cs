namespace AudioBookGenerator.Data;

/// <summary>The characters that the names in a book belong to, with the most used one first.</summary>
/// <param name="TextId">Comes from the text of the book, so a corrected book gets a new cast.</param>
/// <param name="Characters">The characters.</param>
public sealed record BookCast(string TextId, IReadOnlyList<CastName> Characters);
