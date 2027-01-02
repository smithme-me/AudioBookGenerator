using AudioBookGenerator.App.Views;
using AudioBookGenerator.Data;
using AudioBookGenerator.ViewModels;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;

namespace AudioBookGenerator.App.Tests;

/// <summary>The choice of the characters from the books, with the books and chapters in a drawer.</summary>
public sealed class CastingViewTests
{
    private static async Task<TestWindow> OpenListAsync()
    {
        TestWindow test = await TestWindow.OpenWithBookAsync();
        test.FindCharactersOf("Stone Lantern");
        test.PressFind();
        await test.WaitForFindAsync();
        return test;
    }

    private static void Press(TestWindow test, string button) => test.Click(test.Find<Button>(b => b.Name == button), new Point(10, 10));

    private static bool IsInWindow(TestWindow test, string control)
    {
        Control? found = test.Window.GetVisualDescendants().OfType<Control>().FirstOrDefault(c => c.Name == control && c.IsEffectivelyVisible);
        return found is not null && found.TranslatePoint(new Point(5, 5), test.Window)!.Value.X < test.Window.Bounds.Width - 40;
    }

    /// <summary>A click on a drawer that still moves can miss its button, so an open drawer is one that is completely in the window.</summary>
    private static bool HasSlid(TestWindow test, bool isOpen)
    {
        if (!isOpen)
        {
            return !IsInWindow(test, "AllReading");
        }

        Border drawer = test.Find<Border>(b => b.Classes.Contains("drawer"));
        return drawer.TranslatePoint(new Point(drawer.Bounds.Width, 0), test.Window)!.Value.X <= test.Window.Bounds.Width + 0.01;
    }

    /// <summary>The drawer takes a moment to slide.</summary>
    private static async Task SlideAsync(TestWindow test, bool isOpen)
    {
        for (int i = 0; i < 100 && !HasSlid(test, isOpen); i++)
        {
            await Task.Delay(20, TestContext.Current.CancellationToken);
            TestWindow.Settle();
        }

        Assert.Equal(isOpen, test.Find<SplitView>().IsPaneOpen);
        Assert.True(HasSlid(test, isOpen));
    }

    [AvaloniaFact]
    public async Task The_chapters_are_in_a_drawer_that_closes_with_its_button_with_escape_or_with_a_click_beside_it()
    {
        using TestWindow test = await OpenListAsync();
        await SlideAsync(test, isOpen: false);

        Press(test, "ShowChaptersButton");
        await SlideAsync(test, isOpen: true);
        test.Click(test.Find<CheckBox>(c => c.Name == "AllReading"), new Point(10, 10));
        Assert.False(test.Main.Characters.Casting.Tree.IsChecked);
        test.Click(test.Find<CheckBox>(c => c.Name == "AllReading"), new Point(10, 10));
        Assert.True(test.Main.Characters.Casting.IsChoosingChapters);
        Press(test, "HideChaptersButton");
        await SlideAsync(test, isOpen: false);

        Press(test, "ShowChaptersButton");
        await SlideAsync(test, isOpen: true);
        test.Window.KeyPress(Key.Escape, RawInputModifiers.None, PhysicalKey.Escape, keySymbol: null);
        await SlideAsync(test, isOpen: false);

        Press(test, "ShowChaptersButton");
        await SlideAsync(test, isOpen: true);
        test.Click(test.Find<ListBox>(l => l.Name == "CastList"), new Point(40, 200));
        await SlideAsync(test, isOpen: false);
        Assert.False(test.Main.Characters.Casting.IsChoosingChapters);
    }

    [AvaloniaFact]
    public async Task The_close_button_of_the_drawer_works_during_a_run_and_the_choices_do_not()
    {
        using TestWindow test = await OpenListAsync();
        test.Services.Model.Gate = new TaskCompletionSource().Task;
        Task run = test.Main.Characters.Casting.ReadAllCommand.ExecuteAsync(null);
        Assert.False(test.Main.Run.IsIdle);

        Press(test, "ShowChaptersButton");
        await SlideAsync(test, isOpen: true);
        Assert.False(test.Find<CheckBox>(c => c.Name == "AllReading").IsEffectivelyEnabled);
        Assert.False(test.Find<TreeView>(t => t.Name == "ReadingTree").IsEffectivelyEnabled);
        Assert.False(test.Find<Button>(b => b.Name == "ReadAllButton").IsEffectivelyEnabled);
        Assert.True(test.Find<Button>(b => b.Name == "HideChaptersButton").IsEffectivelyEnabled);
        Press(test, "HideChaptersButton");
        await SlideAsync(test, isOpen: false);

        Assert.False(test.Main.Run.IsIdle);
        test.Main.Run.StopCommand.Execute(null);
        await run;
    }

    [AvaloniaFact]
    public async Task The_tab_key_does_not_go_into_the_closed_drawer()
    {
        using TestWindow test = await OpenListAsync();
        await SlideAsync(test, isOpen: false);
        test.Find<Button>(b => b.Name == "FindAgainButton").Focus();
        List<string?> names = [];
        for (int i = 0; i < 30; i++)
        {
            test.Window.KeyPress(Key.Tab, RawInputModifiers.None, PhysicalKey.Tab, keySymbol: null);
            TestWindow.Settle();
            names.Add((test.Window.FocusManager.GetFocusedElement() as Control)?.Name);
        }

        Assert.Contains("ShowChaptersButton", names);
        Assert.DoesNotContain("AllReading", names);
        Assert.DoesNotContain("HideChaptersButton", names);
    }

    [AvaloniaFact]
    public async Task A_row_offers_to_merge_and_to_separate_and_the_list_can_be_made_again()
    {
        using TestWindow test = await OpenListAsync();
        Book book = test.Services.Projects.GetBooks("The Lanterns")[0];
        BookCast cast = Assert.IsType<BookCast>(test.Services.Projects.GetCast("The Lanterns", book));
        test.Services.Projects.SaveCast(
            "The Lanterns", book, cast with { Characters = [.. cast.Characters, new CastName("Scout", ["Scout"], [], IsAnimal: false, 1)] });

        await test.Main.Characters.Casting.FindCommand.ExecuteAsync(null);
        TestWindow.Settle();

        test.Choose(test.Find<Grid>(g => g.Name == "CastRow"), "Merge");
        Assert.Equal(2, test.Main.Characters.Casting.Cast.Rows.Count);
        test.Dialogs.ChosenNames.Enqueue("Scout");
        Press(test, "MergeButton");
        Assert.Equal("Scout", Assert.Single(test.Main.Characters.Casting.Cast.Rows).OtherNames);

        test.Dialogs.ChosenNames.Enqueue("Scout");
        test.Choose(test.Find<Grid>(g => g.Name == "CastRow"), "Separate");
        Assert.Equal(2, test.Main.Characters.Casting.Cast.Rows.Count);

        Press(test, "FindAgainButton");
        Assert.Contains("again", Assert.Single(test.Dialogs.Confirmations), StringComparison.Ordinal);
    }

    [AvaloniaFact]
    public void The_choice_dialog_searches_and_closes_with_the_answer()
    {
        var choice = new ChoiceViewModel("Merge", "Who?", [new("Nolan", ""), new("Ollie Barnes", "Ollie")], "Merge");
        var dialog = new ChoiceWindow { DataContext = choice };
        dialog.Show();
        TestWindow.Settle();
        ListBox list = Assert.IsType<ListBox>(dialog.FindControl<ListBox>("ChoiceList"));
        Button confirm = Assert.IsType<Button>(dialog.FindControl<Button>("ConfirmButton"));
        Assert.True(dialog.FindControl<TextBox>("ChoiceFilter")?.IsFocused);
        Assert.False(confirm.IsEffectivelyEnabled);

        dialog.KeyTextInput("oll");
        TestWindow.Settle();
        Assert.Equal(1, list.ItemCount);
        list.SelectedIndex = 0;
        TestWindow.Settle();
        TestWindow.ClickInPopup(confirm);

        Assert.Equal("Ollie Barnes", choice.Result?.Name);
        Assert.False(dialog.IsVisible);
    }

    [AvaloniaFact]
    public async Task One_box_checks_all_characters_and_a_row_has_a_button_for_its_own_profile()
    {
        using TestWindow test = await OpenListAsync();
        CheckBox all = test.Find<CheckBox>(c => c.Name == "AllCast");
        test.Click(all, new Point(10, 10));
        Assert.True(all.IsChecked);
        test.Click(all, new Point(10, 10));
        Assert.False(all.IsChecked);
        Assert.StartsWith("0 of ", test.Main.Characters.Casting.Cast.Label, StringComparison.Ordinal);
        Assert.False(test.Find<Button>(b => b.Name == "WriteButton").IsEffectivelyEnabled);

        Press(test, "WriteOneButton");
        await Assert.IsAssignableFrom<Task>(test.Main.Characters.Casting.WriteOneCommand.ExecutionTask);

        Assert.Equal("New or changed profiles: Malin.", test.Main.Run.Status);
    }
}
