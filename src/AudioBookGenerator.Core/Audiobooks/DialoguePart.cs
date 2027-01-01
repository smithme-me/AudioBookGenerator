namespace AudioBookGenerator.Core.Audiobooks;

/// <summary>Narration, or the words between two quotation marks.</summary>
public sealed record DialoguePart(string Text, bool IsSpeech, bool EndsParagraph);
