namespace AudioBookGenerator.Data;

/// <summary>The chapter that an event without a chapter of its own stands directly above or below.</summary>
public sealed record EventPlace(ChapterRef Chapter, bool IsBefore);
