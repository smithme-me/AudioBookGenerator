using AudioBookGenerator.App.Views;
using AudioBookGenerator.Data;
using AudioBookGenerator.Tests;
using AudioBookGenerator.ViewModels.Audiobooks;
using AudioBookGenerator.ViewModels.Casting;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;

namespace AudioBookGenerator.App.Tests;

/// <summary>The chapters, the narrators and the speakers of the audiobook, with clicks.</summary>
public sealed class AudioViewTests
{
    private static CheckBox AllBooks(TestWindow test) => test.Find<CheckBox>(c => c.Name == "AllBooks");

    private static RowButton Row(TestWindow test, string title) =>
        test.Find<RowButton>(b => b.DataContext is GraphRowViewModel row && row.Title == title);

    private static IEnumerable<string> Selected(TestWindow test) =>
        test.Window.GetVisualDescendants().OfType<RowButton>().Where(b => b.Classes.Contains("selected"))
            .Select(b => b.DataContext).OfType<ChapterRowViewModel>().Select(r => r.Title);

    private static void Click(TestWindow test, string title, RawInputModifiers keys)
    {
        // Right of the button that closes a book.
        Point point = Row(test, title).TranslatePoint(new Point(60, 10), test.Window)!.Value;
        test.Window.MouseDown(point, MouseButton.Left, keys);
        test.Window.MouseUp(point, MouseButton.Left, keys);
        TestWindow.Settle();
    }

    private static async Task<TestWindow> OpenAsync()
    {
        TestWindow test = await TestWindow.OpenWithBookAsync();
        test.OpenTab("Audio");
        return test;
    }

    /// <summary>A book that names Ana once, Ben 2 times and Cid 3 times.</summary>
    private static async Task<TestWindow> OpenWithNamesAsync()
    {
        TestWindow test = await TestWindow.OpenAsync();
        await test.Services.Projects.AddBookAsync(
            "The Lanterns", "Names", [new("One", "So Ana met Ben, and Ben met Cid, and Cid met Cid.")], TestContext.Current.CancellationToken);
        string[] words = ["Ana", "Ben", "Cid"];
        IEnumerable<string> names = words.Select(n => $$"""{"word":"{{n}}","kind":"person","fullName":""}""");
        test.Services.Model.Answer = _ => $$"""{"names":[{{string.Join(",", names)}}]}""";
        test.Main.Settings.ModelName = "qwen";
        await test.Main.RefreshCommand.ExecuteAsync(null);
        await test.Main.FindCharactersCommand.ExecuteAsync(["Names"]);
        await test.Main.Characters.Casting.FindCommand.ExecuteAsync(null);
        test.OpenTab("Audio");
        return test;
    }

    [AvaloniaFact]
    public async Task The_first_chapter_is_selected_after_an_import()
    {
        using TestWindow test = await OpenAsync();

        Assert.Null(AllBooks(test).IsChecked);
        Assert.Equal(["Chapter 1"], Selected(test));
    }

    [AvaloniaFact]
    public async Task The_box_selects_all_chapters_and_the_next_click_selects_none()
    {
        using TestWindow test = await OpenAsync();

        test.Click(AllBooks(test), new Point(10, 10));
        Assert.Equal(["Chapter 1", "Chapter 2"], Selected(test));

        test.Click(AllBooks(test), new Point(10, 10));
        Assert.Empty(Selected(test));
    }

    [AvaloniaFact]
    public async Task A_click_on_a_chapter_selects_it_and_the_keys_select_more()
    {
        using TestWindow test = await OpenAsync();

        Click(test, "Chapter 2", RawInputModifiers.None);
        Assert.Equal(["Chapter 2"], Selected(test));

        Click(test, "Chapter 1", RawInputModifiers.Shift);
        Assert.Equal(["Chapter 1", "Chapter 2"], Selected(test));

        Click(test, "Chapter 2", RawInputModifiers.Control);
        Assert.Equal(["Chapter 1"], Selected(test));

        Click(test, "Stone Lantern", RawInputModifiers.None);
        Assert.Equal(["Chapter 1", "Chapter 2"], Selected(test));
    }

    [AvaloniaFact]
    public async Task The_keyboard_selects_chapters_too()
    {
        using TestWindow test = await OpenAsync();
        Row(test, "Chapter 1").Focus();

        test.Window.KeyPress(Key.Down, RawInputModifiers.None, PhysicalKey.ArrowDown, keySymbol: null);
        test.Window.KeyPress(Key.Enter, RawInputModifiers.Control, PhysicalKey.Enter, keySymbol: null);
        TestWindow.Settle();

        Assert.True(Row(test, "Chapter 2").IsFocused);
        Assert.Equal(["Chapter 1", "Chapter 2"], Selected(test));
    }

    [AvaloniaFact]
    public async Task A_right_click_on_a_chapter_opens_the_list_of_narrators_for_it()
    {
        using TestWindow test = await OpenAsync();
        Point point = Row(test, "Chapter 2").TranslatePoint(new Point(10, 10), test.Window)!.Value;

        test.Window.MouseDown(point, MouseButton.Right);
        test.Window.MouseUp(point, MouseButton.Right);
        TestWindow.Settle();

        Flyout menu = Assert.IsType<Flyout>(test.Find<Button>(b => b.Name == "NarratorButton").Flyout);
        Assert.True(menu.IsOpen);
        DockPanel list = Assert.IsType<DockPanel>(menu.Content);
        TestWindow.ClickInPopup(list.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Text == "Malin"));
        Assert.False(menu.IsOpen);
        Assert.Equal(["", "Told by Malin"], test.Main.Books.Tree.Books[0].Chapters.Select(c => c.Narrator));
    }

    /// <summary>The line of Malin is the second one, and Malin is in the first chapter only.</summary>
    private static void ClickLineOfMalin(TestWindow test) =>
        test.Click(Row(test, "Chapter 1").GetVisualDescendants().OfType<TrackView>().Single(), new Point(27, 16));

    private static StackPanel CardOf(TestWindow test)
    {
        Flyout flyout = Assert.IsType<Flyout>(FlyoutBase.GetAttachedFlyout(test.Find<Panel>(p => p.Name == "Page")));
        return Assert.IsType<StackPanel>(flyout.Content);
    }

    [AvaloniaFact]
    public async Task A_click_on_a_line_opens_a_card_that_leads_to_the_profile_and_selects_no_chapter()
    {
        using TestWindow test = await OpenAsync();
        Click(test, "Chapter 2", RawInputModifiers.None);

        ClickLineOfMalin(test);

        Assert.Equal(["Chapter 2"], Selected(test));
        StackPanel card = CardOf(test);
        Assert.Contains(card.GetVisualDescendants().OfType<TextBlock>(), t => t.Text == "No voice yet");
        Assert.False(card.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "CardCastingButton").IsVisible);
        Assert.Equal("Malin", test.Find<TrackView>().OpenLane?.Name);

        TestWindow.ClickInPopup(card.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "CardProfileButton"));

        Assert.Equal((1, "Malin"), (test.Main.Page, test.Main.Characters.Selected?.Name));
        Assert.Null(test.Main.Audio.Graph.Card);
    }

    [AvaloniaFact]
    public async Task The_card_leads_to_the_row_of_the_character_in_the_list_from_the_books()
    {
        using TestWindow test = await TestWindow.OpenWithBookAsync();
        test.FindCharactersOf("Stone Lantern");
        test.Click(test.Find<Button>(b => b.Name == "FindButton"), new Point(10, 10));
        test.OpenTab("Audio");

        ClickLineOfMalin(test);
        TestWindow.ClickInPopup(CardOf(test).GetVisualDescendants().OfType<Button>().Single(b => b.Name == "CardCastingButton"));

        ListBox list = test.Find<ListBox>(l => l.Name == "CastList");
        Assert.Equal("Malin", Assert.IsType<CastRowViewModel>(list.SelectedItem).Name);
    }

    [AvaloniaFact]
    public async Task A_click_on_the_point_of_a_chapter_or_beside_the_lines_selects_the_chapter()
    {
        using TestWindow test = await OpenAsync();
        TrackView track = Row(test, "Chapter 2").GetVisualDescendants().OfType<TrackView>().Single();

        test.Click(track, new Point(9, 16));
        Assert.Equal(["Chapter 2"], Selected(test));

        test.Click(track, new Point(27, 16));
        Assert.Empty(Selected(test));
        Assert.Null(test.Main.Audio.Graph.Card);
    }

    [AvaloniaFact]
    public async Task Many_lines_get_a_bar_and_the_titles_keep_their_place()
    {
        using TestWindow test = await OpenAsync();
        for (int i = 0; i < 90; i++)
        {
            test.Services.Projects.SaveCharacter("The Lanterns", SampleBook.Character($"Person {i:00}"));
        }

        await test.Main.RefreshCommand.ExecuteAsync(null);
        TestWindow.Settle();
        LaneScrollBar bar = test.Find<LaneScrollBar>();
        TrackView track = test.Find<TrackView>();
        Assert.Equal(EdgesOf(track), EdgesOf(bar));
        Assert.True(bar.TranslatePoint(default, test.Window)!.Value.Y > Row(test, "Chapter 2").TranslatePoint(default, test.Window)!.Value.Y);
        Assert.True(test.Find<TextBlock>(t => t.Text == "Chapter 1").Bounds.Width > 100);

        bar.Value = bar.Maximum;
        TestWindow.Settle();

        Assert.Equal(bar.Maximum, test.Find<TrackView>().Offset);
        Assert.Equal((92 * TrackView.LaneWidth) - track.Bounds.Width, bar.Maximum);

        Point point = track.TranslatePoint(new Point(10, 10), test.Window)!.Value;
        test.Window.MouseWheel(point, new Vector(0, 1), RawInputModifiers.Shift);
        TestWindow.Settle();
        Assert.Equal(bar.Maximum - (3 * TrackView.LaneWidth), track.Offset);

        (double Left, double Right) EdgesOf(Visual part)
        {
            double left = part.TranslatePoint(default, test.Window)!.Value.X;
            return (left, left + part.Bounds.Width);
        }
    }

    [AvaloniaFact]
    public async Task The_button_of_a_book_hides_its_chapters_and_selects_nothing()
    {
        using TestWindow test = await OpenAsync();
        Button fold = test.Find<Button>(b => b.Classes.Contains("fold"));

        test.Click(fold, new Point(10, 10));
        Assert.Equal(["Stone Lantern"], Titles());

        test.Click(fold, new Point(10, 10));
        Assert.Equal(["Stone Lantern", "Chapter 1", "Chapter 2"], Titles());
        Assert.Equal(["Chapter 1"], Selected(test));

        IEnumerable<string> Titles() =>
            test.Window.GetVisualDescendants().OfType<RowButton>().Select(b => b.DataContext).OfType<GraphRowViewModel>().Select(r => r.Title);
    }

    [AvaloniaFact]
    public async Task Two_selected_rows_have_a_gap_and_their_lines_have_none()
    {
        using TestWindow test = await OpenAsync();
        test.Click(AllBooks(test), new Point(10, 10));

        IEnumerable<Border> cards = Rows().Select(r => r.GetVisualDescendants().OfType<Border>().First(b => b.Name == "Back"));
        (double Top, double Bottom)[] backs = [.. cards.Select(EdgesOf)];
        (double Top, double Bottom)[] lines = [.. Rows().Select(r => EdgesOf(r.GetVisualDescendants().OfType<TrackView>().Single()))];

        Assert.Equal(4, backs[1].Top - backs[0].Bottom);
        Assert.Equal(lines[0].Bottom, lines[1].Top);

        RowButton[] Rows() => [Row(test, "Chapter 1"), Row(test, "Chapter 2")];

        (double Top, double Bottom) EdgesOf(Visual part)
        {
            double top = part.TranslatePoint(default, test.Window)!.Value.Y;
            return (top, top + part.Bounds.Height);
        }
    }

    [AvaloniaFact]
    public async Task The_rephrases_open_in_a_drawer_below_the_toolbar_and_save_what_the_user_types()
    {
        using TestWindow test = await OpenAsync();
        Button open = test.Find<Button>(b => b.Name == "RephrasesButton");
        test.Click(open, new Point(10, 10));
        SplitView drawer = test.Find<SplitView>(s => s.Name == "RephrasesDrawer");
        Assert.True(drawer.IsPaneOpen);

        test.Main.Audio.Rephrases.AddCommand.Execute(null);
        TestWindow.Settle();
        TextBox[] boxes = [.. drawer.GetVisualDescendants().OfType<TextBox>()];
        Assert.True(boxes[0].IsFocused);
        test.Type(boxes[0], "Tynes");
        test.Type(boxes[1], "Tines");

        // The toolbar stays free, and its button takes the cursor out of the box.
        test.Click(open, new Point(10, 10));

        Assert.False(drawer.IsPaneOpen);
        Assert.Equal([new Rephrase("Tynes", "Tines")], test.Services.Projects.GetRephrases("The Lanterns"));
    }

    [AvaloniaFact]
    public async Task The_speakers_are_at_the_right_end_of_the_toolbar_after_the_button_that_adds_characters()
    {
        using TestWindow test = await OpenAsync();

        Rect add = PlaceOf("AddCharactersButton");
        Rect speakers = PlaceOf("SpeakersButton");
        Rect bar = Within(test.Find<Border>(b => b.Classes.Contains("toolbarRow")));

        Assert.Equal(bar.Right - 10, speakers.Right, 1.0);
        Assert.Equal(speakers.Left - 8, add.Right, 1.0);
        Assert.True(PlaceOf("NarratorButton").Right < PlaceOf("RephrasesButton").Left);
        Assert.True(PlaceOf("RephrasesButton").Right < add.Left);

        Rect PlaceOf(string name) => Within(test.Find<Control>(c => c.Name == name));

        Rect Within(Control control) => new(control.TranslatePoint(default, test.Window)!.Value, control.Bounds.Size);
    }

    [AvaloniaFact]
    public async Task The_filter_hides_a_speaker_and_stays_open_for_the_next_one()
    {
        using TestWindow test = await OpenAsync();
        DropDownButton open = test.Find<DropDownButton>(b => b.Name == "SpeakersButton");
        test.Click(open, new Point(10, 10));
        DockPanel list = Assert.IsType<DockPanel>(Assert.IsType<Flyout>(open.Flyout).Content);

        TestWindow.ClickInPopup(list.GetVisualDescendants().OfType<CheckBox>().Single(c => c.Name == "VoicedBox"));
        Assert.Equal("1 of 2 speakers", open.Content);
        TestWindow.ClickInPopup(list.GetVisualDescendants().OfType<CheckBox>().Single(c => c.Name == "VoicelessBox"));

        Assert.True(open.Flyout.IsOpen);
        Assert.Equal("0 of 2 speakers", open.Content);
        Assert.Empty(Assert.IsType<GraphTrack>(test.Find<TrackView>().Track).Lanes);

        TestWindow.ClickInPopup(list.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "AllSpeakersButton"));
        Assert.Equal("All speakers", open.Content);
    }

    [AvaloniaFact]
    public async Task The_slider_and_the_search_of_the_filter_work_in_its_list()
    {
        using TestWindow test = await OpenWithNamesAsync();
        DropDownButton open = test.Find<DropDownButton>(b => b.Name == "SpeakersButton");
        test.Click(open, new Point(10, 10));
        DockPanel list = Assert.IsType<DockPanel>(Assert.IsType<Flyout>(open.Flyout).Content);
        Slider from = list.GetVisualDescendants().OfType<Slider>().Single(l => l.Name == "FromSlider");
        Slider to = list.GetVisualDescendants().OfType<Slider>().Single(l => l.Name == "ToSlider");
        Assert.Equal((0, 2, "All speakers"), (from.Value, to.Value, open.Content));

        // The narrator and the profile of Malin, which no list counts, always show.
        Drag(from, 0.5);
        Assert.Equal((1, 2, "4 of 5 speakers"), (from.Value, to.Value, open.Content));
        Drag(to, -0.5);
        Assert.Equal((1, 1, "3 of 5 speakers"), (from.Value, to.Value, open.Content));
        Assert.Equal("Main (2 to 2 times)", test.Main.Audio.Graph.Filter.RangeLabel);
        Drag(to, -0.5);
        Assert.Equal((0, 0), (from.Value, to.Value));

        ZoneStrip strip = list.GetVisualDescendants().OfType<ZoneStrip>().Single();
        Assert.Equal("Main", Assert.Single(strip.Zones ?? []).Name);
        TestWindow.ClickInPopup(strip);
        Assert.Equal((0, 2, "All speakers"), (from.Value, to.Value, open.Content));
        Assert.All(list.GetVisualDescendants().OfType<SignalBars>().Skip(2), b => Assert.Equal(4, b.Level));

        list.GetVisualDescendants().OfType<TextBox>().Single().Text = "be";
        TestWindow.Settle();
        Assert.Equal(["Ben"], list.GetVisualDescendants().OfType<LaneDot>().Select(d => d.Lane?.Name));

        // The share is of the way that the middle of a handle can go.
        static void Drag(Slider slider, double share)
        {
            Thumb handle = slider.GetVisualDescendants().OfType<Thumb>().Single();
            TopLevel top = TopLevel.GetTopLevel(slider)!;
            Point start = handle.TranslatePoint(new Point(10, 10), top)!.Value;
            Point end = start + new Point(share * (slider.Bounds.Width - 20), 0);
            top.MouseDown(start, MouseButton.Left);
            top.MouseMove(end);
            top.MouseUp(end, MouseButton.Left);
            TestWindow.Settle();
        }
    }

    [AvaloniaFact]
    public async Task The_handles_of_the_slider_stay_at_their_characters_when_the_number_of_steps_changes()
    {
        using TestWindow test = await OpenWithNamesAsync();
        DropDownButton open = test.Find<DropDownButton>(b => b.Name == "SpeakersButton");
        test.Click(open, new Point(10, 10));
        DockPanel list = Assert.IsType<DockPanel>(Assert.IsType<Flyout>(open.Flyout).Content);
        Slider[] sliders = [.. list.GetVisualDescendants().OfType<Slider>()];
        sliders[0].Value = 1;
        TestWindow.Settle();
        Assert.Equal((2, 1, 2), (sliders[0].Maximum, sliders[0].Value, sliders[1].Value));

        // Ana has the fewest uses.
        var book = new Book("Names");
        BookCast cast = Assert.IsType<BookCast>(test.Services.Projects.GetCast("The Lanterns", book));
        test.Services.Projects.SaveCast("The Lanterns", book, cast with { Characters = [.. cast.Characters.Where(c => c.Name != "Ana")] });
        await test.Main.RefreshCommand.ExecuteAsync(null);
        TestWindow.Settle();
        Assert.Equal((1, 0, 1), (sliders[0].Maximum, sliders[0].Value, sliders[1].Value));

        test.Services.Projects.SaveCast("The Lanterns", book, cast);
        test.Main.Audio.Graph.Rows.OfType<BookRowViewModel>().Single().ToggleCommand.Execute(null);
        await test.Main.RefreshCommand.ExecuteAsync(null);
        TestWindow.Settle();
        Assert.Equal((2, 1, 2), (sliders[0].Maximum, sliders[0].Value, sliders[1].Value));
        Assert.False(Assert.IsType<BookRowViewModel>(Assert.Single(test.Main.Audio.Graph.Rows)).IsExpanded);
    }

    [AvaloniaFact]
    public async Task The_titles_are_left_of_the_lines_which_start_at_the_same_place_in_each_row()
    {
        using TestWindow test = await OpenAsync();

        TrackView[] tracks = [.. test.Window.GetVisualDescendants().OfType<TrackView>()];
        double line = Assert.Single(tracks.Select(t => t.TranslatePoint(default, test.Window)!.Value.X).Distinct());

        double title = test.Find<TextBlock>(t => t.Text == "Chapter 1").TranslatePoint(default, test.Window)!.Value.X;
        Assert.Equal(3, tracks.Length);
        Assert.True(title < line);
    }

    [AvaloniaFact]
    public void The_app_has_the_recording_of_the_narrator()
    {
        byte[] wav = App.ReadNarratorVoice();

        Assert.Equal("RIFF"u8.ToArray(), wav[..4]);
        Assert.True(wav.Length > 100_000);
    }

    [AvaloniaFact]
    public async Task A_click_in_the_list_of_narrators_sets_the_narrator_and_closes_the_list()
    {
        using TestWindow test = await OpenAsync();
        Button open = test.Find<Button>(b => b.Name == "NarratorButton");
        test.Click(open, new Point(10, 10));
        DockPanel list = Assert.IsType<DockPanel>(Assert.IsType<Flyout>(open.Flyout).Content);

        TestWindow.ClickInPopup(list.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Text == "Malin"));

        Assert.False(open.Flyout.IsOpen);
        Assert.True(test.Find<TextBlock>(t => t.Text == "Told by Malin").IsEffectivelyVisible);
    }
}
