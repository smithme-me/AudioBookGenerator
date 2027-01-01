using AudioBookGenerator.App.Views;
using AudioBookGenerator.Data;
using AudioBookGenerator.Tests;
using AudioBookGenerator.ViewModels.Timeline;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;

namespace AudioBookGenerator.App.Tests;

/// <summary>The personas and the timeline, with clicks, and the settings dialog.</summary>
public sealed class TimelineViewTests
{
    private static async Task<TestWindow> OpenAsync()
    {
        TestWindow test = await TestWindow.OpenAsync();
        await test.Services.Projects.AddBookAsync("The Lanterns", "Stone Lantern", SampleBook.Chapters, TestContext.Current.CancellationToken);
        await test.Main.RefreshCommand.ExecuteAsync(null);
        TestWindow.Settle();
        test.Dialogs.Texts.Enqueue("Herald");
        test.Choose("Malin", "Add a persona");
        test.OpenTab("Timeline");
        return test;
    }

    private static Button AddButton(TestWindow test) => test.Find<Button>(b => b.Content is "Add what happens here");

    private static Character Malin(TestWindow test) => Assert.Single(test.Services.Projects.GetCharacters("The Lanterns"));

    private static ToggleButton Row(TestWindow test, string title) =>
        test.Find<ToggleButton>(b => b.Classes.Contains("moment") && b.DataContext is TimelineRowViewModel row && row.Title == title);

    [AvaloniaFact]
    public async Task A_click_on_a_chapter_opens_it_and_a_click_on_a_persona_puts_it_there()
    {
        using TestWindow test = await OpenAsync();
        Assert.DoesNotContain(test.Window.GetVisualDescendants().OfType<ToggleButton>(), b => b.Classes.Contains("persona"));

        test.Click(Row(test, "Chapter 2"), new Point(100, 10));
        ToggleButton persona = test.Find<ToggleButton>(b => b.Classes.Contains("persona"));
        Assert.False(persona.IsChecked);
        test.Click(persona, new Point(10, 10));

        Assert.Equal([SampleBook.Chapter("Chapter 2")], Assert.Single(Malin(test).Personas).Chapters);
        Assert.True(test.Find<ToggleButton>(b => b.Classes.Contains("persona")).IsChecked);

        test.Click(Row(test, "Chapter 2"), new Point(100, 10));
        Assert.DoesNotContain(test.Window.GetVisualDescendants().OfType<ToggleButton>(), b => b.Classes.Contains("persona"));
    }

    [AvaloniaFact]
    public async Task A_new_pin_takes_the_cursor_and_the_next_click_saves_its_text()
    {
        using TestWindow test = await OpenAsync();
        test.Click(Row(test, "Chapter 1"), new Point(100, 10));

        test.Click(AddButton(test), new Point(5, 5));
        TextBox pin = test.Find<TextBox>(t => t.Classes.Contains("pin"));
        Assert.True(pin.IsFocused);
        test.Window.KeyTextInput("She falls.");
        test.Click(AddButton(test), new Point(5, 5));

        Assert.Equal(["She falls.", ""], test.Services.Projects.GetTimeline("The Lanterns").Events.Select(e => e.Text));
        Assert.Equal(2, test.Window.GetVisualDescendants().OfType<TextBox>().Count(t => t.Classes.Contains("pin")));
    }

    [AvaloniaFact]
    public async Task The_plus_between_two_chapters_shows_under_the_pointer_and_adds_an_event_there()
    {
        using TestWindow test = await OpenAsync();
        Button slot = Slot(test, "Chapter 1");
        Grid mark = slot.GetVisualDescendants().OfType<Grid>().Single(g => g.Name == "Mark");
        Assert.Equal(0, mark.Opacity);
        test.Window.MouseMove(slot.TranslatePoint(new Point(300, 5), test.Window)!.Value);
        Assert.True(slot.IsPointerOver);

        test.Click(slot, new Point(300, 5));
        Assert.True(test.Find<TextBox>(t => t.Classes.Contains("pin")).IsFocused);
        test.Window.KeyTextInput("She sleeps.");
        test.Click(Slot(test, "Chapter 1"), new Point(300, 5));

        IReadOnlyList<StoryEvent> events = test.Services.Projects.GetTimeline("The Lanterns").Events;
        Assert.Equal(["", "She sleeps."], events.Select(e => e.Text));
        Assert.All(events, e => Assert.Equal(new EventPlace(SampleBook.Chapter("Chapter 1"), IsBefore: false), e.Place));
    }

    [AvaloniaFact]
    public async Task A_new_event_leaves_a_scrolled_page_where_it_is()
    {
        using TestWindow test = await TestWindow.OpenAsync();
        ChapterText[] chapters = [.. Enumerable.Range(1, 60).Select(i => new ChapterText($"Chapter {i}", "Text."))];
        await test.Services.Projects.AddBookAsync("The Lanterns", "Stone Lantern", chapters, TestContext.Current.CancellationToken);
        await test.Main.RefreshCommand.ExecuteAsync(null);
        test.OpenTab("Timeline");
        TestWindow.Settle();
        ScrollViewer scroll = test.Find<ScrollViewer>(s => s.Name == "TimelineScroll");
        scroll.Offset += new Vector(0, Top(test, Slot(test, "Chapter 40")) - 300);
        TestWindow.Settle();
        Vector offset = scroll.Offset;
        Assert.True(offset.Y > 1000);

        test.Click(Slot(test, "Chapter 40"), new Point(300, 5));

        Assert.Equal(offset, scroll.Offset);
        TextBox pin = test.Find<TextBox>(t => t.Classes.Contains("pin"));
        Assert.True(pin.IsFocused);
        Assert.InRange(Top(test, pin), 300, 400);
    }

    private static double Top(TestWindow test, Visual control) => control.TranslatePoint(default, test.Window)!.Value.Y;

    private static Button Slot(TestWindow test, string title) =>
        test.Find<Button>(b => b.Classes.Contains("slot") && b.DataContext is TimelineRowViewModel row && row.Title == title);

    [AvaloniaFact]
    public async Task Another_persona_saves_the_text_in_the_profile_before_it()
    {
        using TestWindow test = await OpenAsync();
        test.OpenTab("Appearance");
        test.Type(test.Find<TextBox>(t => t.PlaceholderText == "Malin: black"), "white");

        test.Click(test.Node("Malin"), new Point(5, 5));

        Assert.Equal("white", Assert.Single(Malin(test).Personas).Fields[CharacterField.Hair]);
        Assert.Equal("black", Malin(test).Get(CharacterField.Hair));
        Assert.True(test.Find<TextBox>(t => t.Text == "black").IsEffectivelyVisible);
    }

    [AvaloniaFact]
    public async Task The_settings_dialog_has_a_tab_for_each_group()
    {
        using TestWindow test = await TestWindow.OpenAsync();
        var dialog = new SettingsWindow { DataContext = test.Main.Settings };
        dialog.Show();
        TestWindow.Settle();

        TabControl tabs = Assert.IsType<TabControl>(dialog.FindControl<TabControl>("SettingsTabs"));
        Assert.Equal(["Text model", "Thinking", "Speech", "Audio", "Projects", "Appearance"], tabs.Items.OfType<TabItem>().Select(t => t.Header));
        TextBox address = dialog.GetVisualDescendants().OfType<TextBox>().Single(t => t.Name == "ModelAddressBox");
        address.Text = "http://other:1";

        Assert.Equal("http://other:1", test.Services.Settings.Load().ModelAddress);
        dialog.Close();
    }
}
