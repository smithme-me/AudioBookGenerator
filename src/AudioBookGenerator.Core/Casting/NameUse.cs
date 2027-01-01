namespace AudioBookGenerator.Core.Casting;

/// <summary>A word that the book uses as a name or as a title.</summary>
/// <param name="Word">The word.</param>
/// <param name="Count">The number of times that the book uses it with a capital.</param>
/// <param name="Forms">The longer names with this word, such as "Captain Greg", with the most used one first.</param>
/// <param name="Before">The names and titles that stand directly before it, with the number of times.</param>
/// <param name="Samples">Short cuts of the text around the word, from the start to the end of the book.</param>
public sealed record NameUse(
    string Word, int Count, IReadOnlyList<string> Forms, IReadOnlyDictionary<string, int> Before, IReadOnlyList<string> Samples);
