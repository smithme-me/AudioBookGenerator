namespace AudioBookGenerator.Core.Audiobooks;

/// <summary>The subject is the chapter, or the character for a voice.</summary>
public sealed record AudiobookProgress(AudiobookStage Stage, int Step, int Steps, string Subject);
