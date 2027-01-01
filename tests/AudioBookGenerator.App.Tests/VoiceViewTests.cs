using AudioBookGenerator.App.Views;
using AudioBookGenerator.Data;
using AudioBookGenerator.Tests;
using AudioBookGenerator.ViewModels.Characters;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;

namespace AudioBookGenerator.App.Tests;

/// <summary>The voice panel, the audio button and the end of the app, with clicks.</summary>
public sealed class VoiceViewTests
{
    [AvaloniaFact]
    public async Task A_typed_description_goes_into_the_sample_of_the_next_click()
    {
        using TestWindow test = await TestWindow.OpenAsync();
        test.OpenTab("Voice");

        test.Type(test.Find<TextBox>(t => t.Name == "VoiceTextBox"), "A cold voice.");
        test.Click(test.Find<Button>(b => b.Name == "MakeVoiceButton"), new Point(10, 10));

        Assert.Equal("A cold voice.", Assert.Single(test.Services.Speech.Designed).Description);
        Character malin = Assert.Single(test.Services.Projects.GetCharacters("The Lanterns"));
        Assert.Equal("A cold voice.", malin.Get(CharacterField.VoiceDescription));
        Assert.Equal($"Malin/{Assert.Single(malin.Voices).Id}.wav", test.Services.Player.Playing);
        Assert.True(test.Find<TextBlock>(t => t.Text == "Sample 1").IsEffectivelyVisible);
    }

    [AvaloniaTheory]
    [InlineData("WriteButton", "VoiceTextBox", "SeedTextBox", "MakeVoiceButton")]
    [InlineData("GuideButton", "VoiceChart", "SeedTextBox", "MakeVoiceButton")]
    [InlineData("FileButton", "ImportSampleButton")]
    [InlineData("OtherButton", "OtherVoices")]
    public async Task Each_option_shows_only_its_own_fields_and_the_words(string option, params string[] shown)
    {
        string[] options = ["WriteButton", "GuideButton", "FileButton", "OtherButton"];
        string[] fields = ["VoiceTextBox", "VoiceChart", "ImportSampleButton", "OtherVoices", "SeedTextBox", "MakeVoiceButton"];
        using TestWindow test = await TestWindow.OpenAsync();
        test.OpenTab("Voice");
        test.Click(test.Find<RadioButton>(b => b.Name == "FileButton"), new Point(10, 10));

        test.Click(test.Find<RadioButton>(b => b.Name == option), new Point(10, 10));

        Control[] visible = [.. test.Window.GetVisualDescendants().OfType<Control>().Where(c => c.IsEffectivelyVisible)];
        Assert.Equal(option, Assert.Single(visible.OfType<RadioButton>(), b => options.Contains(b.Name) && b.IsChecked == true).Name);
        Assert.Equal(shown.Order(), visible.Select(c => c.Name ?? "").Where(fields.Contains).Order());
        Assert.Contains(visible, c => c.Name == "SampleTextBox");
    }

    [AvaloniaFact]
    public async Task A_click_on_import_sample_adds_the_recording()
    {
        using TestWindow test = await TestWindow.OpenAsync();
        test.OpenTab("Voice");
        test.Dialogs.PickedFile = "My voice.mp3";
        test.Dialogs.Import = _ => { };

        test.Click(test.Find<RadioButton>(b => b.Name == "FileButton"), new Point(10, 10));
        test.Click(test.Find<Button>(b => b.Name == "ImportSampleButton"), new Point(10, 10));
        for (int i = 0; i < 200 && Voices(test).Count == 0; i++)
        {
            await Task.Delay(10, TestContext.Current.CancellationToken);
            TestWindow.Settle();
        }

        Assert.Equal("Imported from My voice.mp3", Assert.Single(Voices(test)).Description);
        Assert.True(test.Find<TextBlock>(t => t.Text == "Voice only. Imported from My voice.mp3").IsEffectivelyVisible);
    }

    [AvaloniaFact]
    public async Task A_drag_in_the_chart_changes_the_description()
    {
        using TestWindow test = await TestWindow.OpenAsync();
        test.OpenTab("Voice");
        test.Click(test.Find<RadioButton>(b => b.Name == "GuideButton"), new Point(10, 10));
        RadarChart chart = test.Find<RadarChart>(c => c.Name == "VoiceChart");
        chart.BringIntoView();
        TestWindow.Settle();
        Point start = chart.TranslatePoint(chart.PointOf(0, 2), test.Window)!.Value;
        Point end = chart.TranslatePoint(chart.PointOf(0, 0), test.Window)!.Value;

        test.Window.MouseDown(start, MouseButton.Left);
        test.Window.MouseMove(end);
        test.Window.MouseUp(end, MouseButton.Left);
        TestWindow.Settle();

        Assert.Equal("The voice is very low-pitched.", test.Find<SelectableTextBlock>(t => t.Name == "GuideText").Text);
        Character malin = Assert.Single(test.Services.Projects.GetCharacters("The Lanterns"));
        Assert.Equal("The voice is very low-pitched.", malin.Get(CharacterField.VoiceDescription));
        Assert.Equal(9, test.Find<ItemsControl>(c => c.Name == "FacetSliders").ItemCount);
    }

    [AvaloniaFact]
    public async Task Another_character_shows_its_own_voice_and_changes_no_other()
    {
        using TestWindow test = await TestWindow.OpenAsync();
        var levels = new Dictionary<VoiceQuality, int> { [VoiceQuality.Pitch] = 0 };
        var first = new VoiceTraits { Gender = VoiceGender.Male, Mood = "calm", Accent = "Irish", Details = "It lisps.", Age = 40, Levels = levels };

        Character[] people =
        [
            SampleBook.Character("Joel") with { Voice = first },
            SampleBook.Character("Kell") with { Voice = new VoiceTraits { Kind = VoiceKind.Machine } },
        ];

        foreach (Character person in people)
        {
            test.Services.Projects.SaveCharacter("The Lanterns", person);
        }

        await test.Main.RefreshCommand.ExecuteAsync(null);
        TestWindow.Settle();

        foreach (string name in (string[])["Joel", "Malin", "Joel", "Kell", "Malin", "Kell"])
        {
            test.Main.Characters.Selected = test.Main.Characters.Rows.Single(r => r.Name == name);
            TestWindow.Settle();
            test.OpenTab("Voice");
            Assert.Equal(name == "Malin", test.Find<RadioButton>(b => b.Name == "WriteButton").IsChecked);
        }

        IReadOnlyList<Character> saved = test.Services.Projects.GetCharacters("The Lanterns");
        Assert.All(saved, c => Assert.False(c.IsEdited));
        Assert.Same(first, saved.Single(c => c.Name == "Joel").Voice);
        Assert.Equal("Machine", test.Find<ComboBox>(b => b.Name == "VoiceSpeakerBox").SelectedItem);
    }

    /// <summary>With other rows, a list could write the value of the last character into the next one.</summary>
    [AvaloniaTheory]
    [InlineData("VoiceSpeakerBox")]
    [InlineData("VoiceGenderBox")]
    [InlineData("VoiceMoodBox")]
    public async Task A_list_of_the_form_keeps_its_rows_for_another_character(string list)
    {
        using TestWindow test = await TestWindow.OpenAsync();
        foreach (string name in (string[])["Joel", "Kell"])
        {
            test.Services.Projects.SaveCharacter("The Lanterns", SampleBook.Character(name) with { Voice = new VoiceTraits() });
        }

        await test.Main.RefreshCommand.ExecuteAsync(null);
        test.Main.Characters.Selected = test.Main.Characters.Rows.Single(r => r.Name == "Joel");
        TestWindow.Settle();
        test.OpenTab("Voice");
        object? rows = test.Find<ComboBox>(b => b.Name == list).ItemsSource;

        test.Main.Characters.Selected = test.Main.Characters.Rows.Single(r => r.Name == "Kell");
        TestWindow.Settle();

        Assert.NotNull(rows);
        Assert.Same(rows, test.Find<ComboBox>(b => b.Name == list).ItemsSource);
    }

    [AvaloniaFact]
    public async Task The_tree_marks_a_character_with_a_sample()
    {
        using TestWindow test = await TestWindow.OpenAsync();
        PathIcon mark = Assert.Single(test.Node("Malin").GetVisualDescendants().OfType<PathIcon>());
        Assert.False(mark.IsEffectivelyVisible);

        test.OpenTab("Voice");
        test.Click(test.Find<Button>(b => b.Name == "MakeVoiceButton"), new Point(10, 10));

        Assert.True(mark.IsEffectivelyVisible);
    }

    [AvaloniaFact]
    public async Task A_long_name_leaves_room_for_the_mark()
    {
        using TestWindow test = await TestWindow.OpenAsync();
        string name = string.Concat(Enumerable.Repeat("Long name ", 8)).Trim();
        var voice = new VoiceTake("1", Persona: null, "A cold voice.", "Hello.", IsUsed: true);
        test.Services.Projects.SaveCharacter("The Lanterns", SampleBook.Character(name) with { Voices = [voice] });
        await test.Main.RefreshCommand.ExecuteAsync(null);
        TestWindow.Settle();

        PathIcon mark = Assert.Single(test.Node(name).GetVisualDescendants().OfType<PathIcon>());
        TreeView tree = test.Find<TreeView>(t => t.Name == "CastTree");

        Assert.InRange(mark.TranslatePoint(new Point(mark.Bounds.Width, 0), tree)!.Value.X, 1, tree.Bounds.Width);
    }

    [AvaloniaFact]
    public async Task The_links_below_the_words_change_them_and_put_the_first_text_back()
    {
        using TestWindow test = await TestWindow.OpenAsync();
        test.OpenTab("Voice");
        TextBox words = test.Find<TextBox>(t => t.Name == "SampleTextBox");
        string? first = words.Text;
        test.Type(words, "My own words.");

        test.Click(test.Find<Button>(b => b.Name == "RainbowButton"), new Point(5, 5));
        Assert.StartsWith("When the sunlight", words.Text, StringComparison.Ordinal);
        test.Click(test.Find<Button>(b => b.Name == "MakeVoiceButton"), new Point(10, 10));
        Assert.StartsWith("When the sunlight", Assert.Single(test.Services.Speech.Designed).Text, StringComparison.Ordinal);

        test.Type(words, "My own words.");
        test.Click(test.Find<Button>(b => b.Name == "StandardTextButton"), new Point(5, 5));
        Assert.Equal(first, words.Text);
    }

    [AvaloniaFact]
    public async Task A_typed_seed_makes_the_sample_and_a_click_on_the_seed_of_a_sample_takes_it()
    {
        using TestWindow test = await TestWindow.OpenAsync();
        test.OpenTab("Voice");
        TextBox seed = test.Find<TextBox>(t => t.Name == "SeedTextBox");
        test.Type(seed, "42");
        test.Click(test.Find<Button>(b => b.Name == "MakeVoiceButton"), new Point(10, 10));
        Assert.Equal(42, Assert.Single(test.Services.Speech.Seeds));

        test.Type(seed, "7");
        test.Click(test.Find<TextBlock>(t => t.Text == "Seed 42"), new Point(5, 5));

        Assert.Equal("42", seed.Text);
    }

    [AvaloniaFact]
    public async Task A_click_on_the_voice_of_another_character_uses_it()
    {
        using TestWindow test = await TestWindow.OpenAsync();
        var voice = new VoiceTake("1", Persona: null, "A cold voice.", "Hello.", IsUsed: true);
        test.Services.Audio.SaveTake("The Lanterns", "Joel", "1", [1]);
        test.Services.Projects.SaveCharacter("The Lanterns", SampleBook.Character("Joel") with { Voices = [voice] });
        await test.Main.RefreshCommand.ExecuteAsync(null);
        test.Main.Characters.Selected = test.Main.Characters.Rows.Single(r => r.Name == "Malin");
        TestWindow.Settle();
        test.OpenTab("Voice");
        test.Click(test.Find<RadioButton>(b => b.Name == "OtherButton"), new Point(10, 10));
        Assert.True(test.Find<TextBlock>(t => t.Text == "Joel, sample 1").IsEffectivelyVisible);

        test.Click(test.Find<Button>(b => b is { DataContext: OtherVoiceViewModel, Content: "Copy" }), new Point(5, 5));

        Character malin = test.Services.Projects.GetCharacters("The Lanterns").Single(c => c.Name == "Malin");
        Assert.Equal("A cold voice.", Assert.Single(malin.Voices).Description);
    }

    private static SplitView Drawer(TestWindow test) => test.Find<SplitView>(s => s.Name == "SettingsDrawer");

    /// <summary>Waits for the end of the slide, because a button that moves gets no click.</summary>
    private static async Task PressAsync(TestWindow test, string button)
    {
        test.Click(test.Find<Button>(b => b.Name == button), new Point(10, 10));
        SplitView drawer = Drawer(test);
        Panel pane = drawer.GetVisualDescendants().OfType<Panel>().Single(p => p.Name == "PART_PaneRoot");
        double width = drawer.IsPaneOpen ? drawer.OpenPaneLength : 0;
        for (int i = 0; i < 200 && Math.Abs(pane.Bounds.Width - width) > 0.5; i++)
        {
            await Task.Delay(10, TestContext.Current.CancellationToken);
            TestWindow.Settle();
        }

        Assert.Equal(width, pane.Bounds.Width, 0.5);
    }

    private static IReadOnlyList<VoiceTake> Voices(TestWindow test) =>
        Assert.Single(test.Services.Projects.GetCharacters("The Lanterns")).Voices;

    [AvaloniaFact]
    public async Task A_sample_opens_a_drawer_and_the_settings_that_the_user_heard_become_a_new_sample()
    {
        using TestWindow test = await TestWindow.OpenAsync();
        test.OpenTab("Voice");
        Assert.False(Drawer(test).IsPaneOpen);
        test.Click(test.Find<Button>(b => b.Name == "MakeVoiceButton"), new Point(10, 10));

        await PressAsync(test, "CustomizeButton");
        Assert.True(Drawer(test).IsPaneOpen);
        Assert.True(test.Find<TextBlock>(t => t.Text == "Customize Sample 1").IsEffectivelyVisible);
        Slider[] sliders = [.. Drawer(test).GetVisualDescendants().OfType<Slider>()];
        Assert.Equal([100, 100, 250, 650, 1500, 400, 300], sliders.Select(s => s.Value));

        sliders[0].Value = 85;
        TestWindow.Settle();
        Assert.True(test.Find<TextBlock>(t => t.Text == "85%").IsEffectivelyVisible);
        Button keep = test.Find<Button>(b => b.Name == "KeepButton");
        Assert.False(keep.IsEffectivelyEnabled);
        await PressAsync(test, "RehearseButton");
        Assert.True(keep.IsEffectivelyEnabled);
        await PressAsync(test, "KeepButton");

        Assert.False(Drawer(test).IsPaneOpen);
        Assert.Equal([null, new VoiceSettings { Pace = 85 }], Voices(test).Select(v => v.Settings));
        Assert.True(test.Find<TextBlock>(t => t.Text == "Sample 2").IsEffectivelyVisible);
    }

    [AvaloniaFact]
    public async Task The_settings_lie_over_the_page_which_does_not_move_and_still_takes_clicks()
    {
        using TestWindow test = await TestWindow.OpenAsync();
        test.OpenTab("Voice");
        test.Click(test.Find<Button>(b => b.Name == "MakeVoiceButton"), new Point(10, 10));
        TextBox words = test.Find<TextBox>(t => t.Name == "SampleTextBox");
        Rect before = words.Bounds;

        await PressAsync(test, "CustomizeButton");
        Assert.Equal(before, words.Bounds);
        test.Click(words, new Point(10, 10));
        Assert.True(words.IsFocused);
        test.Services.Player.StopSound();
        test.Click(test.Find<Button>(b => Equals(ToolTip.GetTip(b), "Play")), new Point(10, 10));

        Assert.NotNull(test.Services.Player.Playing);
        Assert.True(Drawer(test).IsPaneOpen);
    }

    [AvaloniaFact]
    public async Task The_close_button_and_escape_close_the_settings_without_a_new_sample()
    {
        using TestWindow test = await TestWindow.OpenAsync();
        test.OpenTab("Voice");
        test.Click(test.Find<Button>(b => b.Name == "MakeVoiceButton"), new Point(10, 10));

        await PressAsync(test, "CustomizeButton");
        await PressAsync(test, "CloseSettingsButton");
        Assert.False(Drawer(test).IsPaneOpen);

        await PressAsync(test, "CustomizeButton");
        Assert.True(Drawer(test).IsPaneOpen);
        test.Window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, keySymbol: null);
        TestWindow.Settle();
        Assert.False(Drawer(test).IsPaneOpen);
        Assert.Null(Assert.Single(Voices(test)).Settings);
    }

    [AvaloniaFact]
    public async Task The_window_hides_and_closes_after_the_speech_server_stopped()
    {
        using TestWindow test = await TestWindow.OpenAsync();
        await Assert.IsType<CharacterViewModel>(test.Main.Characters.Selected).Voice.MakeCommand.ExecuteAsync(null);
        bool isClosed = false;
        test.Window.Closed += (_, _) => isClosed = true;

        test.Window.Close();
        TestWindow.Settle();

        Assert.True(isClosed);
        Assert.Equal(["start Voices", "stop Voices"], test.Services.Servers.Commands);
    }
}
