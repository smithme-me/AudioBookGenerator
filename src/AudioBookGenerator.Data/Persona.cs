namespace AudioBookGenerator.Data;

/// <summary>
/// A version of one character: a stage of life, a second personality, a disguise. It has only the fields that differ from the
/// profile of its character. Two personas can share a chapter, as in a flashback.
/// </summary>
public sealed record Persona(string Name, IReadOnlyDictionary<CharacterField, string> Fields, IReadOnlyList<ChapterRef> Chapters)
{
    /// <summary>Null when the persona has the voice of its character.</summary>
    public VoiceTraits? Voice { get; init; }
}
