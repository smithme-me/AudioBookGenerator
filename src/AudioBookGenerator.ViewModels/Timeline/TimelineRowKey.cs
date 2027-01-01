using AudioBookGenerator.Data;

namespace AudioBookGenerator.ViewModels.Timeline;

/// <summary>The chapter of a row, or the event of a row without a chapter.</summary>
internal readonly record struct TimelineRowKey(ChapterRef? Chapter, StoryEvent? Event);
