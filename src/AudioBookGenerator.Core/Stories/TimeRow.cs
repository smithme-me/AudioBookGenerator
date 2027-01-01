using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Stories;

/// <summary>A chapter with the events that the user put in it, or one event that no chapter tells.</summary>
/// <param name="Chapter">Null for an event without a chapter.</param>
/// <param name="Events">All events of the chapter, or the one event.</param>
public sealed record TimeRow(ChapterRef? Chapter, IReadOnlyList<StoryEvent> Events);
