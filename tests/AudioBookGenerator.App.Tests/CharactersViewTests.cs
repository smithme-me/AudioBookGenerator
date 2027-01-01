using AudioBookGenerator.App.Views;
using AudioBookGenerator.Data;
using AudioBookGenerator.Tests;
using AudioBookGenerator.ViewModels.Characters;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace AudioBookGenerator.App.Tests;

/// <summary>The profile as the user sees it.</summary>
public sealed class CharactersViewTests
{
    [AvaloniaFact]
    public async Task The_profile_has_a_tab_for_each_part_of_a_character()
    {
        using TestWindow test = await TestWindow.OpenAsync();

        TabControl tabs = test.Find<TabControl>(t => t.Name == "ProfileTabs");
        Assert.Equal(["Identity", "Appearance", "Voice", "Timeline"], tabs.Items.OfType<TabItem>().Select(t => t.Header));
        Assert.Equal("Malin", test.Find<TextBox>(t => t.Name == "NameBox").Text);
        Assert.DoesNotContain("Clothing", Labels(test));

        test.OpenTab("Appearance");
        Assert.Contains("Clothing", Labels(test));
        Assert.Equal("character portrait, hair: black", test.Find<TextBox>(t => t.Name == "ImagePromptBox").Text);
    }

    [AvaloniaFact]
    public async Task The_tabs_of_the_profile_are_in_the_line_of_the_page_tabs_and_both_can_be_clicked()
    {
        using TestWindow test = await TestWindow.OpenAsync();
        TabItem page = test.Find<TabItem>(t => t.Header is "Audio");
        TabItem profile = test.Find<TabItem>(t => t.Header is "Identity");
        Assert.Equal(Top(page), Top(profile));
        Assert.True(profile.TranslatePoint(default, page)!.Value.X > page.Bounds.Width);

        test.OpenTab("Voice");
        Assert.True(test.Find<TextBox>(t => t.Name == "VoiceTextBox").IsEffectivelyVisible);
        test.OpenTab("Books");
        Assert.Equal(0, test.Main.Page);

        double Top(Visual tab) => tab.TranslatePoint(default, test.Window)!.Value.Y;
    }

    [AvaloniaFact]
    public async Task The_actions_stand_below_the_last_character_and_stay_in_view_below_a_long_tree()
    {
        using TestWindow test = await TestWindow.OpenAsync();
        Button add = test.Find<Button>(b => b.Name == "AddCharacterButton");
        Border last = test.Node("Malin");
        Assert.InRange(add.TranslatePoint(default, last)!.Value.Y, last.Bounds.Height, last.Bounds.Height + 40);

        foreach (int i in Enumerable.Range(1, 60))
        {
            test.Services.Projects.SaveCharacter("The Lanterns", SampleBook.Character($"Scout {i}"));
        }

        await test.Main.RefreshCommand.ExecuteAsync(null);
        TestWindow.Settle();
        test.Dialogs.Texts.Enqueue("Anya");
        test.Click(add, new Point(10, 10));

        Assert.Equal("Anya", test.Main.Characters.Selected?.Name);
    }

    [AvaloniaFact]
    public async Task The_scroll_bar_of_a_long_tree_is_at_the_edge_of_the_card_and_the_rows_are_not()
    {
        using TestWindow test = await TestWindow.OpenAsync();
        foreach (int i in Enumerable.Range(1, 60))
        {
            test.Services.Projects.SaveCharacter("The Lanterns", SampleBook.Character($"Scout {i}"));
        }

        await test.Main.RefreshCommand.ExecuteAsync(null);
        TestWindow.Settle();
        TreeView tree = test.Find<TreeView>(t => t.Name == "CastTree");
        Border card = tree.GetVisualAncestors().OfType<Border>().First(b => b.Classes.Contains("listField"));

        ScrollBar bar = tree.GetVisualDescendants().OfType<ScrollBar>()
            .Single(b => b is { Orientation: Orientation.Vertical, IsEffectivelyVisible: true });

        TreeViewItem row = tree.GetVisualDescendants().OfType<TreeViewItem>().First();

        Assert.Equal(card.Bounds.Width - card.BorderThickness.Right, Right(bar));
        Assert.Equal(card.Bounds.Width - card.BorderThickness.Right - 8, Right(row));

        double Right(Visual part) => part.TranslatePoint(new Point(part.Bounds.Width, 0), card)!.Value.X;
    }

    [AvaloniaFact]
    public async Task The_image_prompt_can_be_changed_and_made_again()
    {
        using TestWindow test = await TestWindow.OpenAsync();
        test.OpenTab("Appearance");
        TextBox prompt = test.Find<TextBox>(t => t.Name == "ImagePromptBox");
        prompt.BringIntoView();
        TestWindow.Settle();

        test.Type(prompt, "A scout.");
        test.Find<TextBox>(t => t.Text == "black").Focus();
        TestWindow.Settle();
        Assert.Equal("A scout.", test.Services.Projects.GetCharacters("The Lanterns")[0].Get(CharacterField.ImagePrompt));

        prompt.BringIntoView();
        TestWindow.Settle();
        test.Click(test.Find<Button>(b => b.Name == "ResetPromptButton"), new Point(5, 5));

        Assert.Equal("character portrait, hair: black", prompt.Text);
    }

    [AvaloniaFact]
    public async Task The_text_is_saved_when_the_user_opens_another_tab()
    {
        using TestWindow test = await TestWindow.OpenAsync();
        test.OpenTab("Appearance");
        test.Type(test.Find<TextBox>(t => t.Text == "black"), "silver");

        test.OpenTab("Voice");

        Assert.Equal("silver", Hair(test));
    }

    [AvaloniaFact]
    public async Task The_quotes_of_a_field_open_below_a_line_of_text_that_never_has_a_box()
    {
        using TestWindow test = await TestWindow.OpenAsync();
        Fact fact = new(CharacterField.Hair, "black", "Malin had short black hair", SampleBook.Chapter("Chapter 1"));
        test.Services.Projects.SaveCharacter("The Lanterns", SampleBook.Character("Malin", (CharacterField.Hair, "black")) with { Facts = [fact] });
        await test.Main.RefreshCommand.ExecuteAsync(null);
        TestWindow.Settle();
        test.OpenTab("Appearance");
        ToggleButton header = test.Find<ToggleButton>(b => b.Content is "1 quote");
        Point inHeader = header.TranslatePoint(new Point(5, 5), test.Window)!.Value;

        test.Window.MouseMove(inHeader);
        TestWindow.Settle();
        Assert.True(header.IsPointerOver);
        AssertNoBox(header);

        test.Window.MouseDown(inHeader, MouseButton.Left);
        TestWindow.Settle();
        Assert.True(header.IsPressed);
        AssertNoBox(header);

        test.Window.MouseUp(inHeader, MouseButton.Left);
        TestWindow.Settle();
        AssertNoBox(header);
        Assert.Equal("\u201cMalin had short black hair\u201d", test.Find<SelectableTextBlock>().Text);
    }

    [AvaloniaFact]
    public async Task The_page_goes_from_the_profiles_to_a_book_and_back()
    {
        using TestWindow test = await TestWindow.OpenAsync();

        test.Click(test.Find<Button>(b => b.Name == "CastingButton"), new Point(10, 10));
        Assert.True(test.Find<CastingView>().IsEffectivelyVisible);
        Assert.DoesNotContain(test.Window.GetVisualDescendants().OfType<TextBox>(), t => t is { Name: "NameBox", IsEffectivelyVisible: true });
        test.Click(test.Node("Malin"), new Point(5, 5));

        Assert.Equal("Malin", test.Find<TextBox>(t => t.Name == "NameBox").Text);
    }

    [AvaloniaTheory]
    [InlineData("Malin")]
    [InlineData("Ghost")]
    public async Task The_personas_are_hidden_until_the_user_opens_them_and_the_menu_hides_them_again(string node)
    {
        using TestWindow test = await TestWindow.OpenAsync();
        Character joel = SampleBook.Character("Joel") with { Personas = [new Persona("Ghost", new Dictionary<CharacterField, string>(), [])] };
        test.Services.Projects.SaveCharacter("The Lanterns", joel);
        await test.Main.RefreshCommand.ExecuteAsync(null);
        TestWindow.Settle();
        Assert.False(ShowsGhost());

        ToggleButton arrow = test.Find<ToggleButton>(b => b.DataContext is CharacterViewModel { Name: "Joel" });
        test.Click(arrow, new Point(5, 5));
        Assert.True(ShowsGhost());

        test.Choose(node, "Collapse all");

        Assert.False(ShowsGhost());

        bool ShowsGhost() =>
            test.Window.GetVisualDescendants().OfType<TextBlock>().Any(t => t is { Text: "Ghost", IsEffectivelyVisible: true });
    }

    [AvaloniaFact]
    public async Task A_text_is_saved_when_its_box_loses_the_focus()
    {
        using TestWindow test = await TestWindow.OpenAsync();
        test.OpenTab("Appearance");

        test.Type(test.Find<TextBox>(t => t.Text == "black"), "silver");
        Assert.Equal("black", Hair(test));
        test.Find<TextBox>(t => t.Name == "FilterBox").Focus();
        TestWindow.Settle();

        Assert.Equal("silver", Hair(test));
        Assert.Equal("character portrait, hair: silver", test.Find<TextBox>(t => t.Name == "ImagePromptBox").Text);
    }

    [AvaloniaFact]
    public async Task Another_character_saves_the_text_in_the_profile_before_it()
    {
        using TestWindow test = await TestWindow.OpenAsync();
        test.Services.Projects.SaveCharacter("The Lanterns", SampleBook.Character("Joel"));
        await test.Main.RefreshCommand.ExecuteAsync(null);
        TestWindow.Settle();
        test.OpenTab("Appearance");
        test.Type(test.Find<TextBox>(t => t.Text == "black"), "silver");

        test.Click(test.Node("Joel"), new Point(5, 5));

        Assert.Equal("Joel", test.Main.Characters.Selected?.Name);
        Assert.Equal("silver", Hair(test));
        Assert.Empty(test.Services.Projects.GetCharacters("The Lanterns").Single(c => c.Name == "Joel").Fields);
    }

    [AvaloniaFact]
    public async Task The_tree_has_the_name_of_each_character_and_its_personas_below_it()
    {
        using TestWindow test = await TestWindow.OpenAsync();
        test.Dialogs.Texts.Enqueue("Child");

        test.Choose("Malin", "Add a persona");
        Assert.Equal("Child", Assert.IsType<PersonaViewModel>(test.Find<TreeView>().SelectedItem).Name);

        test.Dialogs.Texts.Enqueue("Girl");
        test.Choose("Child", "Rename");
        Assert.Equal("Girl", Assert.Single(test.Services.Projects.GetCharacters("The Lanterns")[0].Personas).Name);
        Assert.True(test.Find<TreeViewItem>(i => i.DataContext is PersonaViewModel).IsSelected);

        test.Choose("Girl", "Delete");
        Assert.True(test.Find<TreeViewItem>().IsSelected);
        Assert.Equal(["Malin"], test.Find<TreeView>().GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text));
        Assert.False(test.Main.Characters.Selected?.HasPersona);
    }

    [AvaloniaFact]
    public async Task A_search_for_a_persona_keeps_its_selection_in_the_tree()
    {
        using TestWindow test = await TestWindow.OpenAsync();
        test.Services.Projects.SaveCharacter("The Lanterns", SampleBook.Character("Joel"));
        await test.Main.RefreshCommand.ExecuteAsync(null);
        TestWindow.Settle();
        test.Dialogs.Texts.Enqueue("Child");
        test.Choose("Malin", "Add a persona");

        test.Type(test.Find<TextBox>(t => t.Name == "FilterBox"), "child");
        Assert.Equal(["Malin"], test.Main.Characters.Rows.Select(r => r.Name));
        test.Main.Characters.FilterText = "";
        TestWindow.Settle();

        Assert.Equal(2, test.Main.Characters.Rows.Count);

        Assert.Equal("Child", test.Main.Characters.SelectedNode?.Name);
        Assert.Equal("Child", Assert.Single(test.Window.GetVisualDescendants().OfType<TreeViewItem>(), i => i.IsSelected).GetVisualDescendants()
            .OfType<TextBlock>().First().Text);
    }

    private static void AssertNoBox(Visual header) =>
        Assert.DoesNotContain(
            header.GetVisualDescendants().OfType<Border>().SelectMany(b => new[] { b.Background, b.BorderBrush }),
            b => b is not (null or ISolidColorBrush { Color.A: 0 }));

    private static string?[] Labels(TestWindow test) =>
        [.. test.Window.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible).Select(t => t.Text)];

    private static string Hair(TestWindow test) =>
        test.Services.Projects.GetCharacters("The Lanterns").Single(c => c.Name == "Malin").Get(CharacterField.Hair);
}
