namespace AudioBookGenerator.Data;

/// <summary>One chapter file: its title, and its text with an empty line between two paragraphs.</summary>
public sealed record ChapterText(string Title, string Text);
