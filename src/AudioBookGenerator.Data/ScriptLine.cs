namespace AudioBookGenerator.Data;

/// <summary>A piece of a chapter that one voice says.</summary>
/// <param name="Text">The words, without quotation marks.</param>
/// <param name="Speaker">The name of a character, also the narrator.</param>
/// <param name="Persona">The persona that speaks; null for the shared profile.</param>
/// <param name="EndsParagraph">A longer pause follows.</param>
public sealed record ScriptLine(string Text, string Speaker, string? Persona, bool EndsParagraph);
