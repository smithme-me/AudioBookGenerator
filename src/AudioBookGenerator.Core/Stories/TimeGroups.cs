using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Stories;

/// <summary>Puts the chapters and the events of a project in order. Each event is in the result, also after its chapter is deleted.</summary>
public static class TimeGroups
{
    private const string Events = "Events";
    private const string NoChapter = "Not in a chapter";

    public static IReadOnlyList<TimeGroup> Of(StoryTimeline timeline, IReadOnlyList<ChapterRef> chapters)
    {
        StoryEvent[] free = [.. timeline.Events.Where(e => e.Chapter is null)];
        ILookup<EventPlace?, StoryEvent> placed = free.ToLookup(e => e.Place);

        TimeRow[] others =
        [
            .. free.Where(e => e.Place is not { } place || !chapters.Contains(place.Chapter)).Select(RowOf),
            .. timeline.Events.Where(e => e.Chapter is { } chapter && !chapters.Contains(chapter)).Select(RowOf),
        ];

        IEnumerable<TimeGroup> books = chapters.GroupBy(c => c.Book)
            .Select(b => new TimeGroup(b.Key, [.. b.SelectMany(c => RowsOf(c, timeline, placed))]));

        string title = chapters.Count == 0 ? Events : NoChapter;
        return others.Length == 0 ? [.. books] : [.. books, new TimeGroup(title, others)];
    }

    /// <summary>The chapter, between the events that stand beside it.</summary>
    private static IEnumerable<TimeRow> RowsOf(ChapterRef chapter, StoryTimeline timeline, ILookup<EventPlace?, StoryEvent> placed) =>
    [
        .. placed[new EventPlace(chapter, IsBefore: true)].Select(RowOf),
        new(chapter, [.. timeline.Events.Where(e => e.Chapter == chapter)]),
        .. placed[new EventPlace(chapter, IsBefore: false)].Select(RowOf),
    ];

    private static TimeRow RowOf(StoryEvent free) => new(Chapter: null, [free]);
}
