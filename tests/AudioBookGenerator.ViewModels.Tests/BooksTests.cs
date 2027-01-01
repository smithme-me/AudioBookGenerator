using AudioBookGenerator.Data;
using AudioBookGenerator.Tests;
using AudioBookGenerator.ViewModels.Books;

namespace AudioBookGenerator.ViewModels.Tests;

/// <summary>The import of a book, and its chapters.</summary>
public sealed class BooksTests : IDisposable
{
    private const string Project = "The Lanterns";

    private static readonly string[] s_five = ["A", "B", "C", "D", "E"];

    private readonly FakeServices _services = new();
    private readonly FakeDialogs _dialogs = new();
    private readonly MainViewModel _main;

    public BooksTests()
    {
        _services.Projects.CreateProject(Project);
        _services.Reader.Source = new SourceText("Stone Lantern", SampleBook.Text);
        _dialogs.PickedFiles = ["C:/books/stone lantern.txt"];
        _main = new MainViewModel(_services, _dialogs) { Settings = { ModelName = "qwen" } };
    }

    public void Dispose() => _services.Dispose();

    private async Task<BooksViewModel> OpenAsync()
    {
        await _main.StartCommand.ExecuteAsync(null);
        return _main.Books;
    }

    private async Task<BooksViewModel> OpenWithBookAsync()
    {
        await _services.Projects.AddBookAsync(Project, "Stone Lantern", SampleBook.Chapters, TestContext.Current.CancellationToken);
        return await OpenAsync();
    }

    private Task<Book> AddSaltLanternAsync() =>
        _services.Projects.AddBookAsync(Project, "Salt Lantern", [new("Prologue", "x")], TestContext.Current.CancellationToken);

    /// <summary>A project with the books A to E.</summary>
    private async Task<BooksViewModel> OpenWithFiveBooksAsync()
    {
        foreach (string title in s_five)
        {
            await _services.Projects.AddBookAsync(Project, title, [new("One", "x")], TestContext.Current.CancellationToken);
        }

        return await OpenAsync();
    }

    private static string Selected(BooksViewModel page) => string.Concat(page.Tree.Books.Where(b => b.IsSelected).Select(b => b.Title));

    private static string InDrawer(BooksViewModel page) => string.Concat(page.DrawerBooks.Select(b => b.Title));

    /// <summary>A small letter is a click, and a capital is a click with Shift.</summary>
    private static void Click(BooksViewModel page, string clicks)
    {
        foreach (char click in clicks)
        {
            BookViewModel book = page.Tree.Books.Single(b => b.Title == char.ToUpperInvariant(click).ToString());
            (char.IsUpper(click) ? page.SelectRangeCommand : page.ToggleBookCommand).Execute(book);
        }
    }

    [Fact]
    public async Task An_import_shows_the_chapters_and_checks_the_first_one()
    {
        BooksViewModel page = await OpenAsync();
        Assert.True(page.Tree.IsEmpty);

        await page.ImportCommand.ExecuteAsync(null);

        BookViewModel book = Assert.Single(page.Tree.Books);
        Assert.Equal(("Stone Lantern", "2 chapters", true), (book.Title, book.Summary, book.IsExpanded));
        Assert.Equal(["Chapter 1", "Chapter 2"], book.Chapters.Select(c => c.Title));
        Assert.Equal([true, false], book.Chapters.Select(c => c.IsChecked));
        Assert.Contains("2 chapters", page.Run.Status, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_cancel_imports_nothing(bool atTheFile)
    {
        BooksViewModel page = await OpenAsync();
        _dialogs.PickedFiles = atTheFile ? [] : ["book.txt"];
        _dialogs.Texts.Enqueue(null);

        await page.ImportCommand.ExecuteAsync(null);

        Assert.True(page.Tree.IsEmpty);
        Assert.Null(page.Run.Status);
        Assert.True(page.Run.IsIdle);
    }

    [Fact]
    public async Task Several_files_are_imported_in_the_order_of_their_names_and_each_gets_its_title()
    {
        BooksViewModel page = await OpenAsync();
        _services.Reader.Files = new Dictionary<string, SourceText>
        {
            ["C:/b/2 Salt Lantern.txt"] = new("Salt Lantern", SampleBook.Text),
            ["D:/a/1 Stone Lantern.txt"] = new("Stone Lantern", SampleBook.Text),
        };

        await page.ImportFilesCommand.ExecuteAsync(["C:/b/2 Salt Lantern.txt", "D:/a/1 Stone Lantern.txt"]);

        Assert.Equal(["Stone Lantern", "Salt Lantern"], page.Tree.Books.Select(b => b.Title));
        Assert.StartsWith("Title of book 2 of 2.", _dialogs.Labels[1], StringComparison.Ordinal);
        Assert.StartsWith("The project has 2 new books, with 4 chapters.", page.Run.Status, StringComparison.Ordinal);
        Assert.Null(page.Run.Error);
    }

    [Fact]
    public async Task A_file_that_fails_or_that_the_user_leaves_out_does_not_stop_the_others()
    {
        BooksViewModel page = await OpenAsync();
        _services.Reader.Error = new DataException("The file is damaged.", innerException: null);
        var good = new SourceText("Stone Lantern", SampleBook.Text);
        _services.Reader.Files = new Dictionary<string, SourceText> { ["b.txt"] = good, ["c.txt"] = good, ["d.txt"] = good };
        _dialogs.Texts.Enqueue(null);

        await page.ImportFilesCommand.ExecuteAsync(["a.mkv", "b.txt", "c.txt", "d.txt"]);

        Assert.Equal("Stone Lantern", Assert.Single(page.Tree.Books).Title);
        Assert.Equal("a.mkv: The file is damaged.\nd.txt: The project already has this book.", page.Run.Error);
        Assert.StartsWith("The book has 2 chapters.", page.Run.Status, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Files_without_a_project_import_nothing()
    {
        var main = new MainViewModel(_services, _dialogs);

        await main.Books.ImportFilesCommand.ExecuteAsync(["book.txt"]);

        Assert.Empty(_dialogs.Labels);
        Assert.Empty(_services.Projects.GetBooks(Project));
    }

    [Fact]
    public async Task The_check_of_a_book_or_of_all_books_is_the_check_of_the_chapters()
    {
        await AddSaltLanternAsync();
        BookTreeViewModel tree = (await OpenWithBookAsync()).Tree;
        BookViewModel stone = tree.Books[1];
        int notices = 0;
        tree.ChecksChanged += (_, _) => notices++;
        Assert.Equal(("1 of 3 chapters", null), (tree.Label, tree.IsChecked));

        tree.IsChecked = false;
        Assert.Equal("3 of 3 chapters", tree.Label);
        Assert.True(tree.IsChecked);
        Assert.Equal(1, notices);

        stone.Chapters[0].IsChecked = false;
        Assert.Null(stone.IsChecked);
        Assert.Null(tree.IsChecked);

        stone.IsChecked = false;
        Assert.True(stone.IsChecked);
        stone.IsChecked = false;
        Assert.False(stone.IsChecked);
        Assert.Equal("1 of 3 chapters", tree.Label);

        tree.IsChecked = true;
        tree.IsChecked = false;
        Assert.Equal("0 of 3 chapters", tree.Label);
        Assert.False(tree.IsChecked);
    }

    [Fact]
    public async Task A_book_that_the_user_opened_stays_open_after_an_import()
    {
        await AddSaltLanternAsync();
        BooksViewModel page = await OpenAsync();
        Assert.True(page.Tree.Books[0].IsExpanded);
        page.Tree.Books[0].IsExpanded = false;

        await page.ImportCommand.ExecuteAsync(null);

        Assert.False(page.Tree.Books[0].IsExpanded);
    }

    [Fact]
    public async Task A_file_that_cannot_be_read_gives_a_message()
    {
        BooksViewModel page = await OpenAsync();
        _services.Reader.Error = new DataException("The file is damaged.", innerException: null);

        await page.ImportCommand.ExecuteAsync(null);

        Assert.Equal("The file is damaged.", page.Run.Error);
        Assert.True(page.Run.IsIdle);
    }

    [Fact]
    public async Task Each_expected_failure_has_its_message()
    {
        Exception[] failures = [new DataException("No.", innerException: null), new HttpRequestException("No."), new TaskCanceledException("No.")];
        BooksViewModel page = await OpenAsync();
        foreach (Exception failure in failures)
        {
            _services.Reader.Error = failure;

            await page.ImportCommand.ExecuteAsync(null);

            Assert.Equal(Errors.Describe(failure), page.Run.Error);
        }
    }

    [Fact]
    public async Task A_bug_is_not_hidden_as_an_error_message()
    {
        BooksViewModel page = await OpenAsync();
        _services.Reader.Error = new InvalidOperationException("A bug");

        await Assert.ThrowsAsync<InvalidOperationException>(() => page.ImportCommand.ExecuteAsync(null));

        Assert.Null(page.Run.Error);
    }

    [Fact]
    public async Task Delete_asks_first_and_keeps_the_characters()
    {
        _services.Projects.SaveCharacter(Project, SampleBook.Character("Malin"));
        BooksViewModel page = await OpenWithBookAsync();

        await page.DeleteCommand.ExecuteAsync(page.Tree.Books[0].Alone);

        Assert.True(page.Tree.IsEmpty);
        Assert.Single(_main.Characters.Rows);
        Assert.Contains("The characters stay", Assert.Single(_dialogs.Confirmations), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Delete_removes_all_selected_books_after_one_question_that_names_them()
    {
        BooksViewModel page = await OpenWithFiveBooksAsync();
        Click(page, "db");

        await page.DeleteCommand.ExecuteAsync(page.DrawerBooks);

        Assert.Equal(["A", "C", "E"], page.Tree.Books.Select(b => b.Title));
        Assert.False(page.HasSelection);
        string question = Assert.Single(_dialogs.Confirmations);
        Assert.StartsWith("Delete these 2 books?", question, StringComparison.Ordinal);
        Assert.EndsWith("\n\nB\nD", question, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_cancel_deletes_no_book_and_keeps_the_selection()
    {
        BooksViewModel page = await OpenWithFiveBooksAsync();
        Click(page, "bd");
        _dialogs.Confirm = false;

        await page.DeleteCommand.ExecuteAsync(page.DrawerBooks);

        Assert.Equal(5, page.Tree.Books.Count);
        Assert.Equal("BD", Selected(page));
    }

    [Fact]
    public async Task A_book_that_cannot_be_deleted_stays_selected_and_does_not_stop_the_others()
    {
        BooksViewModel page = await OpenWithFiveBooksAsync();
        Click(page, "aC");
        _services.Projects.LockedBook = "B";

        await page.DeleteCommand.ExecuteAsync(page.DrawerBooks);

        Assert.Equal(["B", "D", "E"], page.Tree.Books.Select(b => b.Title));
        Assert.Equal(("B", "B"), (Selected(page), InDrawer(page)));
        Assert.Equal("B is in use.", page.Run.Error);
    }

    [Fact]
    public async Task The_way_to_the_characters_opens_their_page_with_only_the_selected_books()
    {
        BooksViewModel page = await OpenWithFiveBooksAsync();
        _main.Page = 0;
        Click(page, "db");

        page.FindCharactersCommand.Execute(page.DrawerBooks);

        Assert.Equal(1, _main.Page);
        Assert.True(_main.Characters.IsCasting);
        Assert.Equal([false, true, false, true, false], _main.Characters.Casting.Tree.Books.Select(b => b.IsChecked));
    }

    [Fact]
    public async Task The_selection_and_its_closed_books_stay_after_an_import()
    {
        await AddSaltLanternAsync();
        BooksViewModel page = await OpenAsync();
        Assert.False(page.HasSelection);
        page.ToggleBookCommand.Execute(page.Tree.Books[0]);
        page.Tree.Books[0].ToggleChaptersCommand.Execute(null);

        await page.ImportCommand.ExecuteAsync(null);

        Assert.Equal([true, false], page.Tree.Books.Select(b => b.IsSelected));
        Assert.Same(page.Tree.Books[0], Assert.Single(page.DrawerBooks));
        Assert.False(page.DrawerBooks[0].IsExpanded);
    }

    [Theory]
    [InlineData("a", "A")]
    [InlineData("ca", "AC")]
    [InlineData("cac", "A")]
    [InlineData("D", "D")]
    [InlineData("bD", "BCD")]
    [InlineData("dB", "BCD")]
    [InlineData("bDE", "BCDE")]
    [InlineData("aeC", "ACDE")]
    [InlineData("acD", "ACD")]
    [InlineData("bccD", "BCD")]
    [InlineData("bbD", "D")]
    [InlineData("bB", "B")]
    [InlineData("aCb", "AC")]
    public async Task A_click_changes_one_book_and_shift_adds_the_books_from_the_last_selected_one(string clicks, string selected)
    {
        BooksViewModel page = await OpenWithFiveBooksAsync();

        Click(page, clicks);

        Assert.Equal((selected, selected), (Selected(page), InDrawer(page)));
        Assert.All(page.DrawerBooks, b => Assert.True(b.IsExpanded));
    }

    [Fact]
    public async Task A_range_can_start_before_a_reload()
    {
        BooksViewModel page = await OpenWithFiveBooksAsync();
        Click(page, "b");

        await _main.RefreshCommand.ExecuteAsync(null);
        Click(page, "D");

        Assert.Equal("BCD", Selected(page));
    }

    [Fact]
    public async Task The_drawer_keeps_the_last_books_while_it_closes()
    {
        BooksViewModel page = await OpenWithFiveBooksAsync();
        Click(page, "aB");

        page.ClearSelectionCommand.Execute(null);

        Assert.False(page.HasSelection);
        Assert.Equal(("", "AB"), (Selected(page), InDrawer(page)));
        Click(page, "D");
        Assert.Equal(("D", "D"), (Selected(page), InDrawer(page)));
    }

    [Fact]
    public async Task The_shelf_ends_with_the_place_for_an_import()
    {
        BooksViewModel page = await OpenAsync();
        Assert.IsType<ImportPlaceViewModel>(Assert.Single(page.Shelf));

        await page.ImportCommand.ExecuteAsync(null);

        Assert.Equal(["Stone Lantern", "Add"], page.Shelf.Select(i => i.Title));
    }

    [Fact]
    public async Task Another_project_starts_without_a_selection_also_for_a_book_with_the_same_title()
    {
        _services.Projects.CreateProject("Other");
        await _services.Projects.AddBookAsync("Other", "Stone Lantern", [new("Prologue", "x")], TestContext.Current.CancellationToken);
        BooksViewModel page = await OpenWithBookAsync();
        page.ToggleBookCommand.Execute(page.Tree.Books[0]);

        await page.OpenAsync("Other");

        Assert.False(page.HasSelection);
        Assert.False(Assert.Single(page.Tree.Books).IsSelected);
    }

    [Fact]
    public async Task The_folder_of_a_book_and_the_file_of_a_chapter_open_in_the_programs_of_the_user()
    {
        BooksViewModel page = await OpenWithBookAsync();
        BookViewModel book = page.Tree.Books[0];

        page.OpenLocationCommand.Execute(book.Alone);
        page.OpenChapterCommand.Execute(book.Chapters[1]);

        Assert.Equal([$"library/{Project}/Stone Lantern"], _dialogs.Folders);
        Assert.Equal([$"library/{Project}/Stone Lantern/Chapter 2.txt"], _dialogs.Files);
    }

    [Fact]
    public async Task Each_selected_book_opens_its_folder_and_a_folder_that_fails_does_not_stop_the_others()
    {
        BooksViewModel page = await OpenWithFiveBooksAsync();
        Click(page, "aC");
        _services.Projects.LockedBook = "B";

        page.OpenLocationCommand.Execute(page.DrawerBooks);

        Assert.Equal([$"library/{Project}/A", $"library/{Project}/C"], _dialogs.Folders);
        Assert.Equal("B is in use.", page.Run.Error);
    }

    [Fact]
    public async Task A_file_that_is_gone_gives_a_message_and_opens_nothing()
    {
        BooksViewModel page = await OpenWithBookAsync();
        BookViewModel book = page.Tree.Books[0];
        _services.Projects.Error = new DataException("The file is not there.", innerException: null);

        page.OpenLocationCommand.Execute(book.Alone);
        Assert.Equal("The file is not there.", page.Run.Error);
        page.Run.ClearCommand.Execute(null);
        page.OpenChapterCommand.Execute(book.Chapters[0]);

        Assert.Equal("The file is not there.", page.Run.Error);
        Assert.Empty(_dialogs.Folders);
        Assert.Empty(_dialogs.Files);
    }

    [Fact]
    public async Task Audio_needs_a_checked_chapter()
    {
        BooksViewModel page = await OpenWithBookAsync();
        page.Tree.SetChecks(_ => false);

        await _main.Audio.MakeAudioCommand.ExecuteAsync(null);

        Assert.Contains("Select one or more chapters", page.Run.Error, StringComparison.Ordinal);
        Assert.Empty(_services.Model.Questions);
    }

    [Fact]
    public async Task A_slow_answer_for_another_book_is_dropped()
    {
        _services.Projects.CreateProject("Other");
        await _services.Projects.AddBookAsync("Other", "Salt Lantern", [new("Prologue", "x")], TestContext.Current.CancellationToken);
        BooksViewModel page = await OpenWithBookAsync();
        var gate = new TaskCompletionSource();
        _services.Projects.Gate = gate.Task;
        Task slow = page.OpenAsync(Project);
        _services.Projects.Gate = Task.CompletedTask;

        await page.OpenAsync("Other");
        gate.SetResult();
        await slow;

        Assert.Equal("Salt Lantern", Assert.Single(page.Tree.Books).Title);
    }
}
