using AudioBookGenerator.Data;
using AudioBookGenerator.Tests;
using AudioBookGenerator.ViewModels.Characters;
using AudioBookGenerator.ViewModels.Timeline;

namespace AudioBookGenerator.ViewModels.Tests;

/// <summary>The pins on the timeline: from the book, and from the user, also without a book.</summary>
public sealed class TimelineTests : IDisposable
{
    private const string Project = "The Lanterns";

    private readonly FakeServices _services = new();
    private readonly FakeDialogs _dialogs = new();
    private readonly MainViewModel _main;

    public TimelineTests()
    {
        _services.Projects.CreateProject(Project);
        _main = new MainViewModel(_services, _dialogs);
    }

    private TimelineViewModel Timeline => Assert.IsType<CharacterViewModel>(_main.Characters.Selected).Timeline;

    private PinViewModel Pin => Assert.Single(Timeline.Groups.SelectMany(g => g.Rows).SelectMany(r => r.Pins));

    private IReadOnlyList<StoryEvent> Events => _services.Projects.GetTimeline(Project).Events;

    public void Dispose() => _services.Dispose();

    private async Task StartAsync(params Character[] characters)
    {
        foreach (Character character in characters)
        {
            _services.Projects.SaveCharacter(Project, character);
        }

        await _main.StartCommand.ExecuteAsync(null);
    }

    private async Task StartWithBookAsync(params Character[] characters)
    {
        await _services.Projects.AddBookAsync(Project, "Stone Lantern", SampleBook.Chapters, TestContext.Current.CancellationToken);
        await StartAsync(characters);
    }

    private static Character InBook(string name, params Scene[] scenes) =>
        SampleBook.Character(name) with { Chapters = [SampleBook.Chapter("Chapter 1")], Scenes = scenes };

    [Fact]
    public async Task An_event_shows_on_the_timeline_of_each_character_in_it()
    {
        await StartWithBookAsync(SampleBook.Character("Joel"), SampleBook.Character("Malin"));

        Timeline.AddToRowCommand.Execute(Timeline.Groups[0].Rows[0]);
        Assert.True(Pin.IsNew);
        Pin.Text = "Joel loses his falcon.";
        Pin.People.Single(p => p.Name == "Malin").IsChecked = true;

        StoryEvent saved = Assert.Single(Events);
        Assert.Equal(("Joel loses his falcon.", SampleBook.Chapter("Chapter 1"), null), (saved.Text, saved.Chapter, saved.Place));
        Assert.Equal(["Joel", "Malin"], saved.Characters);

        _main.Characters.Selected = _main.Characters.Rows[1];
        Assert.Equal(("Joel loses his falcon.", "With Joel"), (Pin.Text, Pin.WithText));
    }

    [Fact]
    public async Task The_events_of_an_older_version_without_a_chapter_show_and_take_others_between_them()
    {
        StoryEvent[] events = [new("One", ["Joel"], Chapter: null), new("Three", ["Joel"], Chapter: null)];
        _services.Projects.SaveTimeline(Project, new StoryTimeline { Events = events });
        await StartWithBookAsync(InBook("Joel"));
        TimelineGroupViewModel group = Timeline.Groups[1];

        Timeline.AddBelowCommand.Execute(group.Rows[0]);
        group.Rows[1].Pins[0].Text = "Two";
        Timeline.AddToTopCommand.Execute(group);
        group.Rows[0].Pins[0].Text = "First";

        Assert.Same(group, Timeline.Groups[1]);
        Assert.Equal(["First", "One", "Two", "Three"], Lines(group));
    }

    [Fact]
    public async Task A_row_is_one_line_until_it_opens_and_stays_open_after_a_change()
    {
        await StartWithBookAsync(InBook("Joel", new Scene(SampleBook.Chapter("Chapter 1"), "He\r\nfalls.", [], IsEdited: false)));
        TimelineRowViewModel row = Timeline.Groups[0].Rows[0];
        Assert.Equal((false, null, "He falls."), (row.IsOpen, row.Opened, row.Preview));

        row.IsOpen = true;
        Assert.Same(row, row.Opened);
        Assert.Equal([true, false], Timeline.Groups[0].Rows.Select(r => r.IsOpen));

        Timeline.AddToRowCommand.Execute(Timeline.Groups[0].Rows[1]);
        Assert.Equal([true, true], Timeline.Groups[0].Rows.Select(r => r.IsOpen));
        Timeline.Groups[0].Rows[1].Pins[0].Text = "He stands up.";
        Assert.Equal("He stands up.", Timeline.Groups[0].Rows[1].Preview);
    }

    [Fact]
    public async Task A_renamed_character_keeps_its_events()
    {
        await StartWithBookAsync(SampleBook.Character("Joel"));
        Timeline.AddToRowCommand.Execute(Timeline.Groups[0].Rows[0]);
        Pin.Text = "He fights.";

        _main.Characters.Rows[0].Name = "Joele";
        _main.Characters.Rows[0].Aliases = "";

        Assert.Equal("He fights.", Pin.Text);
        Assert.Equal(["Joele"], Assert.Single(Events).Characters);
    }

    [Fact]
    public async Task A_saved_text_keeps_the_rows_so_that_the_click_that_saved_it_still_works()
    {
        await StartWithBookAsync(SampleBook.Character("Joel"), SampleBook.Character("Malin"));
        Timeline.AddToRowCommand.Execute(Timeline.Groups[0].Rows[0]);
        TimelineGroupViewModel before = Timeline.Groups[0];

        Pin.Text = "One";
        Pin.People[0].IsChecked = true;
        _main.Characters.Reload();
        Pin.Text = "Two";

        Assert.Same(before, Timeline.Groups[0]);
        Assert.Equal("Two", Assert.Single(Events).Text);
    }

    [Fact]
    public async Task The_scene_of_a_book_shows_and_the_text_of_the_user_replaces_it()
    {
        await StartWithBookAsync(
            InBook("Joel", new Scene(SampleBook.Chapter("Chapter 1"), "He meets the scout.", ["Scout Malin"], IsEdited: false)),
            InBook("Malin") with { Aliases = ["Scout Malin"] });
        Assert.Equal(("He meets the scout.", "With Malin"), (Pin.Text, Pin.WithText));

        Pin.Text = "They meet.";

        Character joel = _services.Projects.GetCharacters(Project)[0];
        Assert.Equal(("They meet.", true), (Assert.Single(joel.Scenes).Text, joel.Scenes[0].IsEdited));
        Assert.False(joel.IsEdited);

        await Timeline.DeletePinCommand.ExecuteAsync(Pin);
        Assert.Empty(Timeline.Groups[0].Rows[0].Pins);
        Assert.Contains("They meet.", Assert.Single(_dialogs.Confirmations), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_chapter_of_an_older_version_shows_what_changes_for_the_character()
    {
        var change = new Fact(CharacterField.Changes, "loses an arm", "they took his arm", SampleBook.Chapter("Chapter 1"));
        await StartWithBookAsync(InBook("Joel") with { Facts = [change] });

        Assert.Equal(("loses an arm", "\u201cthey took his arm\u201d", false), (Pin.Text, Pin.Tip, Pin.CanChange));
    }

    [Fact]
    public async Task All_chapters_show_and_the_ones_without_the_character_are_marked()
    {
        await StartWithBookAsync(InBook("Joel"));

        Assert.Equal([("Chapter 1", true), ("Chapter 2", false)], Timeline.Groups[0].Rows.Select(r => (r.Title, r.HasCharacter)));
    }

    [Fact]
    public async Task An_event_goes_between_two_chapters_and_stays_there()
    {
        await StartWithBookAsync(InBook("Joel"));
        Timeline.AddBelowCommand.Execute(Timeline.Groups[0].Rows[0]);
        TimelineRowViewModel added = Timeline.Groups[0].Rows[1];
        Assert.Equal((true, true, "", false), (added.IsOpen, added.Pins[0].IsNew, added.Title, added.CanAdd));
        added.Pins[0].Text = "Two";
        Assert.Same(added, Timeline.Groups[0].Rows[1]);

        Timeline.AddBelowCommand.Execute(Timeline.Groups[0].Rows[0]);
        Timeline.Groups[0].Rows[1].Pins[0].Text = "One";
        Timeline.AddBelowCommand.Execute(added);
        Timeline.Groups[0].Rows[3].Pins[0].Text = "Three";
        Timeline.AddToTopCommand.Execute(Timeline.Groups[0]);
        Timeline.Groups[0].Rows[0].Pins[0].Text = "First";
        Assert.Equal(["First", "Chapter 1", "One", "Two", "Three", "Chapter 2"], Lines(Timeline.Groups[0]));
    }

    [Fact]
    public async Task A_change_makes_only_the_row_that_differs()
    {
        await StartWithBookAsync(InBook("Joel"));
        TimelineGroupViewModel group = Timeline.Groups[0];
        TimelineRowViewModel[] before = [.. group.Rows];

        Timeline.AddBelowCommand.Execute(before[0]);
        TimelineRowViewModel first = group.Rows[1];
        Timeline.AddBelowCommand.Execute(before[0]);
        Assert.Same(group, Timeline.Groups[0]);
        Assert.Equal([before[0], group.Rows[1], first, before[1]], group.Rows);
        Assert.Equal((true, true), (first.IsOpen, group.Rows[1].Pins[0].IsNew));

        Timeline.AddToRowCommand.Execute(before[1]);
        Assert.Equal([before[0], group.Rows[1], first], group.Rows.Take(3));
        Assert.NotSame(before[1], group.Rows[3]);
        Assert.True(group.Rows[3].IsOpen);
    }

    [Fact]
    public async Task An_event_that_goes_leaves_no_row_and_another_character_does_not_see_it()
    {
        await StartWithBookAsync(InBook("Joel"), SampleBook.Character("Malin"));
        Timeline.AddBelowCommand.Execute(Timeline.Groups[0].Rows[1]);
        Pin.Text = "He sleeps.";
        _main.Characters.SelectedNode = _main.Characters.Rows.Single(r => r.Name == "Malin");
        Assert.Equal(["Chapter 1", "Chapter 2"], Lines(Timeline.Groups[0]));

        _main.Characters.SelectedNode = _main.Characters.Rows.Single(r => r.Name == "Joel");
        Assert.Equal(["Chapter 1", "Chapter 2", "He sleeps."], Lines(Timeline.Groups[0]));
        await Timeline.DeletePinCommand.ExecuteAsync(Pin);
        Assert.Equal(["Chapter 1", "Chapter 2"], Lines(Timeline.Groups[0]));
        Assert.Empty(Events);
    }

    [Fact]
    public async Task An_event_whose_chapter_is_gone_takes_no_new_one_beside_it()
    {
        var lost = new StoryEvent("He falls.", ["Joel"], new ChapterRef("Another book", "1"));
        _services.Projects.SaveTimeline(Project, new StoryTimeline { Events = [lost] });
        await StartAsync(SampleBook.Character("Joel"));

        TimelineGroupViewModel group = Assert.Single(Timeline.Groups);
        Assert.Equal((false, false), (group.CanAdd, group.Rows[0].CanAddBeside));
    }

    private static string[] Lines(TimelineGroupViewModel group) => [.. group.Rows.Select(r => r.Title.Length > 0 ? r.Title : r.Preview)];

    [Fact]
    public async Task An_event_goes_with_its_character_and_one_of_two_characters_stays()
    {
        await StartWithBookAsync(SampleBook.Character("Joel"), SampleBook.Character("Malin"));
        Timeline.AddToRowCommand.Execute(Timeline.Groups[0].Rows[0]);
        Pin.Text = "They fight.";
        Pin.People[0].IsChecked = true;

        await Assert.IsAssignableFrom<ICastNode>(_main.Characters.SelectedNode).DeleteCommand.ExecuteAsync(null);
        Assert.Equal(["Malin"], Assert.Single(Events).Characters);

        _main.Characters.Selected = _main.Characters.Rows[0];
        await Assert.IsAssignableFrom<ICastNode>(_main.Characters.SelectedNode).DeleteCommand.ExecuteAsync(null);
        Assert.Empty(Events);
    }

    [Fact]
    public async Task A_failed_save_of_an_event_gives_a_message_and_the_next_one_saves_it()
    {
        await StartWithBookAsync(SampleBook.Character("Joel"));
        Timeline.AddToRowCommand.Execute(Timeline.Groups[0].Rows[0]);
        _services.Projects.Error = new DataException("The file is in use.", innerException: null);

        Pin.Text = "One";
        Assert.Equal("The file is in use.", Timeline.Error);
        _services.Projects.Error = null;
        Pin.Text = "Two";

        Assert.Null(Timeline.Error);
        Assert.Equal("Two", Assert.Single(Events).Text);
    }
}
