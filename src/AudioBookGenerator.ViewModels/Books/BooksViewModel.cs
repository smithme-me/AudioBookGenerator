using System.Collections.ObjectModel;
using System.ComponentModel;
using AudioBookGenerator.Core.Analysis;
using AudioBookGenerator.Core.Books;
using AudioBookGenerator.Data;
using AudioBookGenerator.ViewModels.Characters;
using AudioBookGenerator.ViewModels.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AudioBookGenerator.ViewModels.Books;

/// <summary>The books of a project: a book file becomes one text file for each chapter.</summary>
public sealed partial class BooksViewModel : ObservableObject
{
    private readonly IAppServices _services;
    private readonly IDialogs _dialogs;
    private readonly LatestRequest _load = new();

    /// <summary>In the order of the clicks: a range starts at the last one.</summary>
    private readonly List<BookViewModel> _selection = [];

    private string? _project;

    /// <summary>The books, and after them the place for the next import.</summary>
    [ObservableProperty]
    private IReadOnlyList<IShelfItem> _shelf;

    internal BooksViewModel(IAppServices services, RunViewModel run, IDialogs dialogs)
    {
        _services = services;
        Run = run;
        Run.PropertyChanged += OnRunChanged;
        _dialogs = dialogs;
        _shelf = [new ImportPlaceViewModel(ImportCommand)];
    }

    /// <summary>The project has other books or characters.</summary>
    internal event EventHandler? ProjectChanged;

    /// <summary>The tree has the books of the project, as they are now.</summary>
    internal event EventHandler? Shown;

    /// <summary>The user wants to go on to the characters of the books with these titles.</summary>
    internal event EventHandler<IReadOnlyList<string>>? CharactersWanted;

    public RunViewModel Run { get; }

    public BookTreeViewModel Tree { get; } = new();

    /// <summary>The selected books, in the order of the shelf. The last ones stay while the drawer slides shut.</summary>
    public ObservableCollection<BookViewModel> DrawerBooks { get; } = [];

    public bool HasSelection => _selection.Count > 0;

    private IProjectStore Store => _services.Data.Projects;

    internal Task OpenAsync(string? project)
    {
        if (project != _project)
        {
            ClearSelection();
        }

        _project = project;
        Run.Clear();
        return ReloadAsync();
    }

    private bool IsIdle() => Run.IsIdle;

    [RelayCommand(CanExecute = nameof(IsIdle))]
    private async Task ImportAsync() =>
        await ImportFilesAsync(await _dialogs.PickFilesAsync("Import books", _services.Data.Books.Extensions));

    /// <summary>For the files that the user drops on the page. A file that fails does not stop the others.</summary>
    [RelayCommand(CanExecute = nameof(IsIdle))]
    private async Task ImportFilesAsync(IReadOnlyList<string> paths)
    {
        if (_project is { } project && paths.Count > 0)
        {
            string[] ordered = [.. paths.OrderBy(Path.GetFileName, StringComparer.CurrentCultureIgnoreCase)];
            await Run.DoAsync("Reading the book.", () => ImportAllAsync(project, ordered));
        }
    }

    private async Task<string?> ImportAllAsync(string project, string[] paths)
    {
        var chapters = new List<int>();
        var problems = new List<string>();
        for (int i = 0; i < paths.Length; i++)
        {
            string file = Path.GetFileName(paths[i]);
            Run.Report($"Reading {file}.", i + 1, paths.Length);
            try
            {
                string label = paths.Length == 1
                    ? "Title of the book"
                    : $"Title of book {i + 1} of {paths.Length}. The project has its books in the order of their titles.";

                if (await ImportOneAsync(project, paths[i], label) is { } plan)
                {
                    chapters.Add(plan.Chapters.Count);
                }
            }
            catch (Exception ex) when (Errors.IsExpected(ex))
            {
                string? problem = Errors.Describe(ex);
                problems.Add(paths.Length == 1 || problem is null ? problem ?? "" : $"{file}: {problem}");
            }
        }

        if (chapters.Count > 0)
        {
            await ReloadAsync();
            ProjectChanged?.Invoke(this, EventArgs.Empty);
        }

        string error = string.Join('\n', problems.Where(p => p.Length > 0));
        Run.Error = error.Length == 0 ? null : error;
        return Describe(chapters);
    }

    /// <summary>Null when the user cancels.</summary>
    private async Task<ImportPlan?> ImportOneAsync(string project, string path, string label)
    {
        ImportPlan plan = await BookImport.ReadAsync(_services.Data.Books, path, CancellationToken.None);
        if (await _dialogs.AskTextAsync("Import a book", label, plan.Title, "Import") is not { } title)
        {
            return null;
        }

        await BookImport.SaveAsync(Store, project, plan with { Title = title }, CancellationToken.None);
        return plan;
    }

    [RelayCommand(CanExecute = nameof(IsIdle))]
    private async Task DeleteAsync(IReadOnlyList<BookViewModel> books)
    {
        // A copy, because the reload changes the list of the drawer.
        BookViewModel[] deleted = [.. books];
        if (_project is not { } project || deleted.Length == 0)
        {
            return;
        }

        string title = deleted.Length == 1 ? "Delete book" : "Delete books";
        if (!await _dialogs.ConfirmAsync(title, DeleteQuestion(deleted), "Delete"))
        {
            return;
        }

        string? problems = DoForEach(deleted, book =>
        {
            Store.DeleteBook(project, book.Book);
            _services.Data.Audio.DeleteLines(project, book.Book);
        });

        await ReloadAsync();
        ProjectChanged?.Invoke(this, EventArgs.Empty);
        if (problems is not null)
        {
            Run.Fail(problems);
        }
    }

    private static string DeleteQuestion(BookViewModel[] books)
    {
        if (books.Length == 1)
        {
            return $"Delete {books[0].Title}? This deletes its chapter files and what the model read in them, and its audio. The characters stay.";
        }

        string titles = string.Join('\n', books.Select(b => b.Title));
        return $"Delete these {books.Length} books? This deletes their chapter files and what the model read in them, and their audio. "
            + $"The characters stay.\n\n{titles}";
    }

    [RelayCommand]
    private void FindCharacters(IReadOnlyList<BookViewModel> books) => CharactersWanted?.Invoke(this, [.. books.Select(b => b.Title)]);

    /// <summary>The other books stay selected.</summary>
    [RelayCommand]
    private void ToggleBook(BookViewModel book)
    {
        if (book.IsSelected)
        {
            book.IsSelected = false;
            _selection.Remove(book);
        }
        else
        {
            Select(book);
        }

        ShowSelection();
    }

    /// <summary>Selects the books from the last selected one to this one, or only this one when no book is selected.</summary>
    [RelayCommand]
    private void SelectRange(BookViewModel book)
    {
        int end = Tree.Books.IndexOf(book);
        int start = HasSelection ? Tree.Books.IndexOf(_selection[^1]) : end;
        for (int i = Math.Min(start, end); i <= Math.Max(start, end); i++)
        {
            Select(Tree.Books[i]);
        }

        Select(book);
        ShowSelection();
    }

    [RelayCommand]
    private void ClearSelection()
    {
        foreach (BookViewModel book in _selection)
        {
            book.IsSelected = false;
        }

        _selection.Clear();
        ShowSelection();
    }

    /// <summary>Makes this book the last selected one. A book that joins the selection shows its chapters.</summary>
    private void Select(BookViewModel book)
    {
        book.IsExpanded |= !book.IsSelected;
        book.IsSelected = true;
        _selection.Remove(book);
        _selection.Add(book);
    }

    private void ShowSelection()
    {
        if (HasSelection)
        {
            TreeNodes.Show(DrawerBooks, [.. Tree.Books.Where(b => b.IsSelected)]);
        }

        OnPropertyChanged(nameof(HasSelection));
    }

    [RelayCommand]
    private void OpenLocation(IReadOnlyList<BookViewModel> books)
    {
        if (_project is { } project)
        {
            ShowProblem(DoForEach(books, book => _dialogs.OpenFolder(Store.FolderOfBook(project, book.Book))));
        }
    }

    [RelayCommand]
    private void OpenChapter(ChapterViewModel chapter)
    {
        if (_project is { } project)
        {
            ShowProblem(DoForEach([chapter], c => _dialogs.OpenFile(Store.FileOfChapter(project, c.Reference))));
        }
    }

    /// <summary>Not Run.Fail: a job can be busy, and its status stays.</summary>
    private void ShowProblem(string? problem) => Run.Error = problem ?? Run.Error;

    /// <summary>The user can move or delete the files while the page shows them. One that fails does not stop the others.</summary>
    /// <returns>The messages of the failures; null without a failure.</returns>
    private static string? DoForEach<T>(IReadOnlyList<T> items, Action<T> work)
    {
        var problems = new List<string>();
        foreach (T item in items)
        {
            try
            {
                work(item);
            }
            catch (DataException ex)
            {
                problems.Add(ex.Message);
            }
        }

        return problems.Count == 0 ? null : string.Join('\n', problems.Distinct());
    }

    internal async Task ReloadAsync()
    {
        Func<bool> isLatest = _load.Start();
        string? project = _project;
        try
        {
            IReadOnlyList<BookChapters> books = await BookTreeViewModel.ReadAsync(Store, project);
            if (isLatest())
            {
                Show(project, books);
            }
        }
        catch (Exception ex) when (Errors.IsExpected(ex))
        {
            if (isLatest())
            {
                Show(project: null, []);
                Run.Fail(Errors.Describe(ex));
            }
        }
    }

    private void Show(string? project, IReadOnlyList<BookChapters> books)
    {
        BookViewModel[] rows =
            [.. books.Select(b => new BookViewModel(b.Book, [.. b.Chapters.Select(c => ChapterOf(project, b.Book, Chapter.From(c)))]))];

        // One chapter at a time is the usual way, so the next one is ready: in the book that has some audio, or else in the first.
        BookViewModel? current = rows.FirstOrDefault(b => b.Chapters.Any(c => c.HasAudio) && !b.Chapters.All(c => c.HasAudio));
        IEnumerable<ChapterViewModel> open = (current is null ? rows : [current]).SelectMany(b => b.Chapters);
        if (open.FirstOrDefault(c => !c.HasAudio) is { } next)
        {
            next.IsChecked = true;
        }

        Tree.Show(rows);
        Shelf = [.. rows, new ImportPlaceViewModel(ImportCommand)];
        KeepSelection(rows);
        Shown?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>A reload makes new rows, and the user keeps the selection.</summary>
    private void KeepSelection(BookViewModel[] rows)
    {
        BookViewModel[] kept = [.. _selection.Select(s => Array.Find(rows, r => r.Title == s.Title)).OfType<BookViewModel>()];
        _selection.Clear();
        _selection.AddRange(kept);
        foreach (BookViewModel book in kept)
        {
            book.IsSelected = true;
        }

        ShowSelection();
    }

    private ChapterViewModel ChapterOf(string? project, Book book, Chapter chapter)
    {
        var reference = new ChapterRef(book.Title, chapter.Text.Title);
        return new ChapterViewModel(book, chapter) { AudioFile = project is null ? null : _services.Data.Audio.FindAudio(project, reference) };
    }

    private void OnRunChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(RunViewModel.IsIdle))
        {
            ImportCommand.NotifyCanExecuteChanged();
            ImportFilesCommand.NotifyCanExecuteChanged();
            DeleteCommand.NotifyCanExecuteChanged();
        }
    }

    private static string? Describe(List<int> chapters) => chapters.Count switch
    {
        0 => null,
        1 => $"The book has {chapters[0]} chapters. Each chapter is a text file that you can correct.",
        _ => $"The project has {chapters.Count} new books, with {chapters.Sum()} chapters. Each chapter is a text file that you can correct.",
    };
}
