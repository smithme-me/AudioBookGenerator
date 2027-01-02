using AudioBookGenerator.App.Views;
using AudioBookGenerator.ViewModels.Books;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Input.Raw;
using Avalonia.Platform.Storage;
using Avalonia.VisualTree;

namespace AudioBookGenerator.App.Tests;

/// <summary>The import, and the way from a book to its characters, with clicks.</summary>
public sealed class BooksViewTests
{
    private static readonly string[] s_boxes = ["All books", "Stone Lantern", "Chapter 1", "Chapter 2"];

    private static readonly (string Title, string Chapter)[] s_more = [("Salt Lantern", "Prologue"), ("Sailors' Lantern", "Epilogue")];

    private static CheckBox Box(TestWindow test, string name) => test.Find<CheckBox>(c => Equals(c.Content, name));

    private static void PressBook(TestWindow test, string title) => test.Click(test.Tile(title), new Point(40, 40));

    private static void PressBookWithShift(TestWindow test, string title) => test.Click(test.Tile(title), new Point(40, 40), RawInputModifiers.Shift);

    /// <summary>The title of a book in the drawer.</summary>
    private static Button Header(TestWindow test, string title) =>
        test.Find<Button>(b => b.Classes.Contains("fold") && b.DataContext is BookViewModel book && book.Title == title);

    private static bool IsShown(TestWindow test, string text) =>
        test.Window.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == text && t.IsEffectivelyVisible);

    /// <summary>The books Salt Lantern and Sailors' Lantern, after Stone Lantern.</summary>
    private static async Task<TestWindow> OpenWithThreeBooksAsync()
    {
        TestWindow test = await TestWindow.OpenWithBookAsync();
        foreach ((string title, string chapter) in s_more)
        {
            await test.Services.Projects.AddBookAsync("The Lanterns", title, [new(chapter, "x")], TestContext.Current.CancellationToken);
        }

        await test.Main.RefreshCommand.ExecuteAsync(null);
        TestWindow.Settle();
        return test;
    }

    private static async Task ClickBookAsync(TestWindow test, string title)
    {
        PressBook(test, title);
        await WaitForSlideAsync(test);
    }

    /// <summary>A button that moves gets no click. An open drawer also slides again when its page comes back.</summary>
    private static async Task WaitForSlideAsync(TestWindow test)
    {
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

    private static SplitView Drawer(TestWindow test) => test.Find<SplitView>(s => s.Name == "BookDrawer");

    [AvaloniaFact]
    public async Task A_click_on_a_book_opens_its_drawer_and_the_next_click_closes_it()
    {
        using TestWindow test = await TestWindow.OpenWithBookAsync();
        Assert.False(Drawer(test).IsPaneOpen);

        await ClickBookAsync(test, "Stone Lantern");
        Assert.True(Drawer(test).IsPaneOpen);
        Assert.All(s_boxes.Skip(1), name => test.Find<TextBlock>(t => t.Text == name));

        await ClickBookAsync(test, "Stone Lantern");
        Assert.False(Drawer(test).IsPaneOpen);
    }

    [AvaloniaFact]
    public async Task The_drawer_keeps_its_width_and_its_chapters_while_it_slides()
    {
        using TestWindow test = await TestWindow.OpenWithBookAsync();
        ItemsControl books = test.Window.GetVisualDescendants().OfType<ItemsControl>().Single(c => c.Name == "SelectedBooks");
        Border drawer = books.GetVisualAncestors().OfType<Border>().Single(b => b.Classes.Contains("drawer"));

        PressBook(test, "Stone Lantern");
        Assert.Equal(340, drawer.Bounds.Width);
        PressBook(test, "Stone Lantern");

        Assert.Equal(340, drawer.Bounds.Width);
        Assert.Equal(1, books.ItemCount);
        Assert.True(IsShown(test, "Chapter 2"));
        Assert.False(drawer.IsEffectivelyEnabled);
    }

    [AvaloniaFact]
    public async Task A_click_on_another_book_adds_it_and_each_book_hides_its_chapters_alone()
    {
        using TestWindow test = await OpenWithThreeBooksAsync();
        await ClickBookAsync(test, "Stone Lantern");

        await ClickBookAsync(test, "Salt Lantern");
        Assert.All(s_boxes.Skip(2).Append("Prologue"), name => Assert.True(IsShown(test, name)));
        Assert.Contains("selected", test.Tile("Stone Lantern").Classes);
        Assert.Contains("selected", test.Tile("Salt Lantern").Classes);

        test.Click(Header(test, "Stone Lantern"), new Point(40, 10));
        Assert.False(IsShown(test, "Chapter 1"));
        Assert.True(IsShown(test, "Prologue"));

        test.Click(Header(test, "Stone Lantern"), new Point(40, 10));
        Assert.True(IsShown(test, "Chapter 1"));
    }

    [AvaloniaFact]
    public async Task A_click_with_shift_selects_the_books_between()
    {
        using TestWindow test = await OpenWithThreeBooksAsync();
        string[] shelf = [.. test.Main.Books.Tree.Books.Select(b => b.Title)];
        await ClickBookAsync(test, shelf[0]);

        PressBookWithShift(test, shelf[2]);
        Assert.Equal(shelf, test.Main.Books.DrawerBooks.Select(b => b.Title));

        PressBook(test, shelf[1]);
        Assert.Equal([shelf[0], shelf[2]], test.Main.Books.DrawerBooks.Select(b => b.Title));
    }

    [AvaloniaFact]
    public async Task The_buttons_of_the_drawer_act_on_all_selected_books()
    {
        using TestWindow test = await OpenWithThreeBooksAsync();
        await ClickBookAsync(test, "Stone Lantern");
        await ClickBookAsync(test, "Salt Lantern");

        test.Click(test.Find<Button>(b => b.Name == "OpenLocationButton"), new Point(10, 10));
        Assert.Equal(2, test.Dialogs.Folders.Count);

        test.Click(test.Find<Button>(b => b.Name == "FindInBookButton"), new Point(10, 10));
        Assert.True(Box(test, "Stone Lantern").IsChecked);
        Assert.True(Box(test, "Salt Lantern").IsChecked);
        Assert.False(Box(test, "Sailors' Lantern").IsChecked);

        test.OpenTab("Books");
        await WaitForSlideAsync(test);
        test.Click(test.Find<Button>(b => b.Name == "DeleteBookButton"), new Point(10, 10));
        Assert.Equal("Sailors' Lantern", Assert.Single(test.Main.Books.Tree.Books).Title);
        Assert.False(Drawer(test).IsPaneOpen);
    }

    [AvaloniaFact]
    public async Task The_close_button_and_escape_close_the_drawer()
    {
        using TestWindow test = await TestWindow.OpenWithBookAsync();

        await ClickBookAsync(test, "Stone Lantern");
        test.Click(test.Find<Button>(b => b.Name == "CloseBookButton"), new Point(10, 10));
        Assert.False(Drawer(test).IsPaneOpen);

        await ClickBookAsync(test, "Stone Lantern");
        Assert.True(Drawer(test).IsPaneOpen);
        test.Window.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
        TestWindow.Settle();
        Assert.False(Drawer(test).IsPaneOpen);
    }

    [AvaloniaFact]
    public async Task The_drawer_opens_the_folder_and_the_chapter_files_and_deletes_the_book()
    {
        using TestWindow test = await TestWindow.OpenWithBookAsync();
        await ClickBookAsync(test, "Stone Lantern");

        test.Click(test.Find<Button>(b => b.Name == "OpenLocationButton"), new Point(10, 10));
        test.Click(test.Find<Button>(b => b.DataContext is ChapterViewModel { Title: "Chapter 2" }), new Point(10, 10));
        Assert.Equal(["library/The Lanterns/Stone Lantern"], test.Dialogs.Folders);
        Assert.Equal(["library/The Lanterns/Stone Lantern/Chapter 2.txt"], test.Dialogs.Files);

        test.Click(test.Find<Button>(b => b.Name == "DeleteBookButton"), new Point(10, 10));
        Assert.True(test.Main.Books.Tree.IsEmpty);
        Assert.False(Drawer(test).IsPaneOpen);
    }

    [AvaloniaFact]
    public async Task The_right_click_menu_of_a_book_acts_on_that_book_and_opens_no_drawer()
    {
        using TestWindow test = await TestWindow.OpenWithBookAsync();
        await test.Services.Projects.AddBookAsync("The Lanterns", "Salt Lantern", [new("Prologue", "x")], TestContext.Current.CancellationToken);
        await test.Main.RefreshCommand.ExecuteAsync(null);
        TestWindow.Settle();

        test.Choose(test.Tile("Salt Lantern"), "Open folder");
        Assert.Equal(["library/The Lanterns/Salt Lantern"], test.Dialogs.Folders);
        Assert.False(Drawer(test).IsPaneOpen);

        test.Choose(test.Tile("Salt Lantern"), "Delete");
        Assert.Equal("Stone Lantern", Assert.Single(test.Main.Books.Tree.Books).Title);

        test.Choose(test.Tile("Stone Lantern"), "Find characters");
        Assert.True(test.Main.Characters.IsCasting);
        Assert.True(Box(test, "Stone Lantern").IsChecked);
    }

    [AvaloniaFact]
    public async Task The_drawer_goes_to_the_characters_of_its_book()
    {
        using TestWindow test = await TestWindow.OpenWithBookAsync();
        await ClickBookAsync(test, "Stone Lantern");

        test.Click(test.Find<Button>(b => b.Name == "FindInBookButton"), new Point(10, 10));

        Assert.True(test.Main.Characters.IsCasting);
        Assert.True(Box(test, "Stone Lantern").IsChecked);
    }

    [AvaloniaFact]
    public async Task The_place_for_an_import_is_after_the_last_book_and_waits_for_a_job()
    {
        using TestWindow test = await TestWindow.StartAsync();
        Button import = test.Find<Button>(b => b.Name == "ImportButton");
        Point empty = import.TranslatePoint(default, test.Window)!.Value;

        await test.Services.Projects.AddBookAsync("The Lanterns", "Salt Lantern", [new("Prologue", "x")], TestContext.Current.CancellationToken);
        await test.Main.RefreshCommand.ExecuteAsync(null);
        TestWindow.Settle();

        import = test.Find<Button>(b => b.Name == "ImportButton");
        Assert.True(import.TranslatePoint(default, test.Window)!.Value.X > empty.X);
        Assert.True(import.IsEffectivelyEnabled);
        test.Main.Run.IsBusy = true;
        TestWindow.Settle();
        Assert.False(import.IsEffectivelyEnabled);
    }

    [AvaloniaFact]
    public async Task Files_that_the_user_drops_are_imported()
    {
        using TestWindow test = await TestWindow.OpenWithBookAsync();
        test.Dialogs.Texts.Enqueue("Salt Lantern");
        string path = Path.Combine(AppContext.BaseDirectory, "Salt Lantern #2 (é).txt");
        await File.WriteAllTextAsync(path, "x", TestContext.Current.CancellationToken);
        using var files = new DataTransfer();
        files.Add(DataTransferItem.CreateFile(await test.Window.StorageProvider.TryGetFileFromPathAsync(path)));
        Border zone = test.Find<Border>(b => b.Name == "DropZone");
        Point at = zone.TranslatePoint(new Point(200, 200), test.Window)!.Value;

        test.Window.DragDrop(at, RawDragEventType.DragEnter, files, DragDropEffects.Copy);
        test.Window.DragDrop(at, RawDragEventType.DragOver, files, DragDropEffects.Copy);
        Assert.Contains("drop", zone.Classes);
        test.Window.DragDrop(at, RawDragEventType.Drop, files, DragDropEffects.Copy);
        TestWindow.Settle();

        Assert.DoesNotContain("drop", zone.Classes);
        Assert.Equal(["Stone Lantern", "Salt Lantern"], test.Main.Books.Tree.Books.Select(b => b.Title));
    }

    [AvaloniaFact]
    public async Task A_drop_of_a_text_does_nothing()
    {
        using TestWindow test = await TestWindow.OpenWithBookAsync();
        using var text = new DataTransfer();
        text.Add(DataTransferItem.CreateText("C:/book.txt"));
        Border zone = test.Find<Border>(b => b.Name == "DropZone");
        Point at = zone.TranslatePoint(new Point(200, 200), test.Window)!.Value;

        test.Window.DragDrop(at, RawDragEventType.DragOver, text, DragDropEffects.Copy);
        Assert.DoesNotContain("drop", zone.Classes);
        test.Window.DragDrop(at, RawDragEventType.Drop, text, DragDropEffects.Copy);

        Assert.Single(test.Main.Books.Tree.Books);
    }

    [AvaloniaFact]
    public async Task The_find_button_runs_the_model_and_the_stop_button_ends_it()
    {
        using TestWindow test = await TestWindow.OpenWithBookAsync();
        test.Services.Model.Gate = new TaskCompletionSource().Task;
        test.FindCharactersOf("Stone Lantern");
        Assert.All(s_boxes, b => Assert.True(Box(test, b).IsChecked));

        test.PressFind();
        Assert.True(test.Find<ProgressBar>(b => b.Name == "RunBar").IsEffectivelyVisible);
        test.Click(test.Find<Button>(b => b.Name == "StopButton"), new Point(10, 10));
        await test.WaitForFindAsync();

        Assert.StartsWith("Stopped.", test.Find<SelectableTextBlock>(t => t.Name == "StatusText").Text, StringComparison.Ordinal);
        Assert.True(test.Main.Run.IsIdle);
    }

    [AvaloniaFact]
    public void The_text_dialog_needs_a_text()
    {
        var dialog = new TextWindow("New project", "Name", "", "Create");
        dialog.Show();
        TestWindow.Settle();
        Button confirm = Assert.IsType<Button>(dialog.FindControl<Button>("ConfirmButton"));
        TextBox answer = Assert.IsType<TextBox>(dialog.FindControl<TextBox>("AnswerBox"));

        Assert.False(confirm.IsEnabled);
        Assert.True(answer.IsFocused);
        answer.Text = "The Lanterns";
        TestWindow.Settle();
        Assert.True(confirm.IsEnabled);

        dialog.Close();
    }
}
