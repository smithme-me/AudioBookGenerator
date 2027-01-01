using AudioBookGenerator.Core.Casting;
using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Audiobooks;

/// <summary>A character in the graph of the voices.</summary>
/// <param name="Name">The name of the character, or <see cref="Roles.Narrator"/>.</param>
/// <param name="HasProfile">False for a character that only the books name.</param>
/// <param name="HasVoice">True with a voice sample.</param>
/// <param name="IsTeller">True for a character that tells a chapter.</param>
/// <param name="Chapters">Where the character is; empty for the standard narrator, who is nobody in the story.</param>
/// <param name="InBooks">The character in the lists of the books; null when these do not have it.</param>
public sealed record VoiceLane(
    string Name, bool HasProfile, bool HasVoice, bool IsTeller, IReadOnlySet<ChapterRef> Chapters, NamedCharacter? InBooks)
{
    /// <summary>True for a line that the audio needs now.</summary>
    public bool IsInUse => HasVoice || IsTeller;
}
