using AudioBookGenerator.Core.Characters;
using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Stories;

/// <summary>The events that the user puts on the timeline. Each method gives the same timeline when nothing changes.</summary>
public static class StoryEvents
{
    public static StoryTimeline Add(StoryTimeline timeline, StoryEvent added) => timeline with { Events = [.. timeline.Events, added] };

    /// <summary>An empty event for the place directly above or below a row.</summary>
    /// <param name="row">The row.</param>
    /// <param name="isBefore">True for the place above the row.</param>
    /// <param name="character">The name of the character that the event is for.</param>
    public static StoryEvent Beside(TimeRow row, bool isBefore, string character)
    {
        if (row.Chapter is { } chapter)
        {
            return new StoryEvent("", [character], Chapter: null) { Place = new EventPlace(chapter, isBefore) };
        }

        return row.Events[0] with { Text = "", Characters = [character] };
    }

    /// <summary>Adds what <see cref="Beside"/> made. Events at the same place are in the order of the list.</summary>
    public static StoryTimeline Insert(StoryTimeline timeline, StoryEvent added, TimeRow row, bool isBefore)
    {
        List<StoryEvent> events = [.. timeline.Events];
        int next = isBefore ? events.Count : 0;
        if (row.Chapter is null)
        {
            next = Math.Max(events.IndexOf(row.Events[0]), 0) + (isBefore ? 0 : 1);
        }

        events.Insert(Math.Min(next, events.Count), added);
        return timeline with { Events = events };
    }

    public static StoryTimeline Change(StoryTimeline timeline, StoryEvent before, StoryEvent after) =>
        timeline.Events.Contains(before) ? timeline with { Events = [.. timeline.Events.Select(e => e == before ? after : e)] } : timeline;

    public static StoryTimeline Remove(StoryTimeline timeline, StoryEvent removed) =>
        timeline.Events.Contains(removed) ? timeline with { Events = [.. timeline.Events.Where(e => e != removed)] } : timeline;

    public static StoryTimeline RenameCharacter(StoryTimeline timeline, string character, string name) =>
        ChangeCharacters(timeline, character, names => [.. names.Select(n => Names.AreSame(n, character) ? name : n)]);

    /// <summary>An event with nobody left in it goes too.</summary>
    public static StoryTimeline RemoveCharacter(StoryTimeline timeline, string character) =>
        ChangeCharacters(timeline, character, names => [.. names.Where(n => !Names.AreSame(n, character))]);

    private static StoryTimeline ChangeCharacters(
        StoryTimeline timeline, string character, Func<IReadOnlyList<string>, IReadOnlyList<string>> change)
    {
        if (!timeline.Events.Any(e => Has(e, character)))
        {
            return timeline;
        }

        IEnumerable<StoryEvent> changed = timeline.Events.Select(e => Has(e, character) ? e with { Characters = change(e.Characters) } : e);
        return timeline with { Events = [.. changed.Where(e => e.Characters.Count > 0)] };
    }

    private static bool Has(StoryEvent storyEvent, string character) => storyEvent.Characters.Any(n => Names.AreSame(n, character));
}
