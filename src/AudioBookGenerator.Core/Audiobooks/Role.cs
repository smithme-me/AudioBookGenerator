namespace AudioBookGenerator.Core.Audiobooks;

/// <summary>Someone who can speak in a chapter. The label is the name for the text model, which has the persona when there is a choice.</summary>
/// <param name="Label">The name in the question and in the answer.</param>
/// <param name="Speaker">The name of the character.</param>
/// <param name="Persona">Null for the shared profile.</param>
/// <param name="About">Other names, gender and role.</param>
public sealed record Role(string Label, string Speaker, string? Persona, string About);
