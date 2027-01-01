namespace AudioBookGenerator.Data;

/// <summary>Something that the user puts on the timeline of one or more characters.</summary>
/// <param name="Text">What happens.</param>
/// <param name="Characters">The names of the characters that take part.</param>
/// <param name="Chapter">The chapter that tells it; null for an event that no chapter tells.</param>
public sealed record StoryEvent(string Text, IReadOnlyList<string> Characters, ChapterRef? Chapter)
{
    /// <summary>For an event between two chapters. Null for one that has no place among them.</summary>
    public EventPlace? Place { get; init; }
}
