using AudioBookGenerator.Core.Stories;
using AudioBookGenerator.Data;
using AudioBookGenerator.Tests;

namespace AudioBookGenerator.Core.Tests;

/// <summary>The events of the user, and their place among the chapters.</summary>
public sealed class StoryEventsTests
{
    private static readonly ChapterRef s_one = SampleBook.Chapter("1");
    private static readonly ChapterRef s_two = SampleBook.Chapter("2");

    private static readonly StoryEvent s_inChapter = new("meets", ["Malin", "Joel"], s_two);
    private static readonly StoryEvent s_free = new("fights", ["Malin"], Chapter: null);

    private static readonly StoryTimeline s_story = new() { Events = [s_inChapter, s_free] };

    /// <summary>"2(meets)" is chapter 2 with an event in it.</summary>
    private static string[] Show(StoryTimeline story, params ChapterRef[] chapters) =>
        [.. TimeGroups.Of(story, chapters).Select(g => $"{g.Title}: {string.Join(", ", g.Rows.Select(Show))}")];

    private static string Show(TimeRow row)
    {
        string texts = string.Join(' ', row.Events.Select(e => e.Text));
        string inside = texts.Length == 0 ? "" : $"({texts})";
        return row.Chapter is { } chapter ? chapter.Chapter + inside : texts;
    }

    [Fact]
    public void Each_event_has_a_place()
    {
        Assert.Equal(["Stone Lantern: 1, 2(meets)", "Not in a chapter: fights"], Show(s_story, s_one, s_two));
        Assert.Equal(["Stone Lantern: 1"], Show(new StoryTimeline(), s_one));
        Assert.Empty(Show(new StoryTimeline()));
    }

    [Fact]
    public void An_event_whose_chapter_is_gone_still_shows()
    {
        Assert.Equal(["Events: fights, meets"], Show(s_story));
        Assert.Equal(["Stone Lantern: 1", "Not in a chapter: fights, meets"], Show(s_story, s_one));
    }

    [Fact]
    public void An_event_beside_a_chapter_follows_it_and_still_shows_when_it_is_gone()
    {
        StoryEvent before = StoryEvents.Beside(new TimeRow(s_one, []), isBefore: true, "Joel");
        StoryEvent after = StoryEvents.Beside(new TimeRow(s_two, []), isBefore: false, "Joel");
        var story = new StoryTimeline { Events = [before with { Text = "a" }, after with { Text = "b" }] };

        Assert.Equal(["Stone Lantern: a, 1, 2, b"], Show(story, s_one, s_two));
        Assert.Equal(["Stone Lantern: 2, b", "Not in a chapter: a"], Show(story, s_two));
    }

    [Theory]
    [InlineData(true, "a, new, b")]
    [InlineData(false, "a, b, new")]
    public void A_new_event_goes_above_or_below_the_one_beside_it(bool isBefore, string expected)
    {
        var story = new StoryTimeline { Events = [new("a", ["Joel"], Chapter: null), new("b", ["Malin"], Chapter: null)] };
        TimeRow row = TimeGroups.Of(story, [])[0].Rows[1];

        StoryEvent added = StoryEvents.Beside(row, isBefore, "Joel") with { Text = "new" };

        Assert.Equal(["Joel"], added.Characters);
        Assert.Equal([$"Events: {expected}"], Show(StoryEvents.Insert(story, added, row, isBefore)));
    }

    [Fact]
    public void Events_follow_the_names_of_their_characters()
    {
        Assert.Equal(["Malin", "Joele"], StoryEvents.RenameCharacter(s_story, "Joel", "Joele").Events[0].Characters);
        Assert.Equal([["Joel"]], StoryEvents.RemoveCharacter(s_story, "Malin").Events.Select(e => e.Characters.ToArray()));
        Assert.Same(s_story, StoryEvents.RenameCharacter(s_story, "Anya", "x"));
        Assert.Same(s_story, StoryEvents.RemoveCharacter(s_story, "Anya"));
    }

    [Fact]
    public void An_event_that_is_gone_changes_nothing()
    {
        var other = new StoryEvent("x", [], Chapter: null);

        Assert.Same(s_story, StoryEvents.Change(s_story, other, s_free));
        Assert.Same(s_story, StoryEvents.Remove(s_story, other));
        Assert.Equal([s_free], StoryEvents.Remove(s_story, s_inChapter).Events);
    }
}
