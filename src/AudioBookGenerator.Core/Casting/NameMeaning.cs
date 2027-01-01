namespace AudioBookGenerator.Core.Casting;

/// <summary>What a word of the book means.</summary>
/// <param name="Word">The word.</param>
/// <param name="Kind">Its kind.</param>
/// <param name="FullName">The full name of the character, or the long form of the title.</param>
public sealed record NameMeaning(string Word, NameKind Kind, string FullName);
