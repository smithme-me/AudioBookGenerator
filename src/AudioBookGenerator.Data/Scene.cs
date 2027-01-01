namespace AudioBookGenerator.Data;

/// <summary>What happens to one character in a chapter.</summary>
/// <param name="Chapter">The chapter.</param>
/// <param name="Text">One or two sentences. Empty when the chapter tells nothing, or when the user took the text away.</param>
/// <param name="With">The names of the other characters that take part.</param>
/// <param name="IsEdited">True when the text is the user's, so that a run on the book keeps it.</param>
public sealed record Scene(ChapterRef Chapter, string Text, IReadOnlyList<string> With, bool IsEdited);
