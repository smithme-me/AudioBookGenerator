using AudioBookGenerator.App.Views;
using AudioBookGenerator.Data;
using AudioBookGenerator.Tests;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace AudioBookGenerator.App.Tests;

/// <summary>The title bar and the keys.</summary>
public sealed class MainWindowTests
{
    [AvaloniaFact]
    public async Task The_settings_button_sits_in_line_with_the_caption_buttons_and_opens_the_settings()
    {
        using TestWindow test = await TestWindow.OpenAsync();

        Button settings = test.Find<Button>(b => b.Name == "SettingsButton");
        Point topLeft = settings.TranslatePoint(default, test.Window)!.Value;
        test.Click(settings, new Point(10, 10));

        Assert.Equal(new Size(45, 30), settings.Bounds.Size);
        Assert.Equal(new Point(test.Window.Bounds.Width - 141 - 45, 0), topLeft);
        Assert.Same(test.Main.Settings, test.Dialogs.Settings);
    }

    [AvaloniaFact]
    public async Task The_window_starts_on_the_books_and_the_characters_come_next()
    {
        using TestWindow test = await TestWindow.StartAsync();

        TabControl pages = test.Find<TabControl>(t => t.Name == "Pages");
        Assert.Equal(["Books", "Characters", "Audio"], pages.Items.OfType<TabItem>().Select(t => t.Header));
        Assert.True(test.Find<BooksView>().IsEffectivelyVisible);

        test.OpenTab("Characters");
        Assert.True(test.Find<CharactersView>().IsEffectivelyVisible);
    }

    [AvaloniaFact]
    public async Task The_project_list_sits_in_the_title_bar()
    {
        using TestWindow test = await TestWindow.OpenAsync();
        ComboBox box = test.Find<ComboBox>(c => c.Name == "ProjectBox");

        Assert.InRange(box.TranslatePoint(new Point(0, box.Bounds.Height), test.Window)!.Value.Y, 1, 48);
        Assert.InRange(box.TranslatePoint(default, test.Window)!.Value.X, 1, 80);
    }

    [AvaloniaFact]
    public async Task Ctrl_F_puts_the_focus_in_the_search()
    {
        using TestWindow test = await TestWindow.OpenAsync();

        test.Window.KeyPressQwerty(PhysicalKey.F, RawInputModifiers.Control);

        Assert.True(test.Find<TextBox>(t => t.Name == "FilterBox").IsFocused);
    }

    [AvaloniaFact]
    public async Task F5_loads_the_page_again()
    {
        using TestWindow test = await TestWindow.OpenAsync();
        test.Services.Projects.SaveCharacter("The Lanterns", SampleBook.Character("Joel"));

        test.Window.KeyPressQwerty(PhysicalKey.F5, RawInputModifiers.None);
        TestWindow.Settle();

        Assert.Equal(2, test.Main.Characters.Rows.Count);
    }

    [AvaloniaFact]
    public async Task The_project_button_makes_a_project_and_opens_it()
    {
        using TestWindow test = await TestWindow.OpenAsync();
        test.Dialogs.Texts.Enqueue("My story");

        test.Click(test.Find<Button>(b => b.Name == "AddProjectButton"), new Point(10, 10));

        Assert.Equal("My story", test.Find<ComboBox>(c => c.Name == "ProjectBox").SelectedItem);
        Assert.Empty(test.Main.Characters.Rows);
    }

    [AvaloniaFact]
    public async Task A_window_without_a_project_tells_how_to_start()
    {
        using TestWindow test = await TestWindow.OpenAsync();

        await test.Main.DeleteProjectCommand.ExecuteAsync(null);
        TestWindow.Settle();

        Assert.True(test.Find<StackPanel>(p => p.Name == "Welcome").IsEffectivelyVisible);
        Assert.DoesNotContain(test.Window.GetVisualDescendants().OfType<TabControl>(), t => t.IsEffectivelyVisible);
    }

    [AvaloniaFact]
    public async Task A_window_that_closes_saves_the_text_in_the_focused_box()
    {
        using TestWindow test = await TestWindow.OpenAsync();
        test.OpenTab("Appearance");
        test.Type(test.Find<TextBox>(t => t.Text == "black"), "silver");

        test.Window.Close();

        Assert.Equal("silver", Assert.Single(test.Services.Projects.GetCharacters("The Lanterns")).Get(CharacterField.Hair));
    }

    [AvaloniaFact]
    public async Task The_project_choice_has_a_box_only_while_it_is_open()
    {
        using TestWindow test = await TestWindow.OpenAsync();
        ComboBox projects = test.Find<ComboBox>(c => c.Name == "ProjectBox");
        Border box = projects.GetVisualDescendants().OfType<Border>().First(b => b.Name == "Background");
        Assert.Equal((Colors.Transparent, Colors.Transparent), (ColorOf(box.Background), ColorOf(box.BorderBrush)));

        projects.IsDropDownOpen = true;
        TestWindow.Settle();
        Assert.NotEqual(Colors.Transparent, ColorOf(box.Background));
        Assert.NotEqual(Colors.Transparent, ColorOf(box.BorderBrush));

        static Color ColorOf(IBrush? brush) => Assert.IsAssignableFrom<ISolidColorBrush>(brush).Color;
    }
}
