using System.ComponentModel;
using AudioBookGenerator.Core.Analysis;
using AudioBookGenerator.Core.Books;
using AudioBookGenerator.Core.Casting;
using AudioBookGenerator.Core.Voices;
using AudioBookGenerator.Data;
using AudioBookGenerator.ViewModels.Books;
using AudioBookGenerator.ViewModels.Interfaces;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AudioBookGenerator.ViewModels.Casting;

/// <summary>The way from the imported books to character profiles: find who is in them, choose, and let the text model write.</summary>
public sealed partial class CastingViewModel : ObservableObject
{
    private readonly IProjectStore _store;
    private readonly IDialogs _dialogs;
    private readonly SpeechHost _host;
    private readonly CastFinder _finder;
    private readonly CastEditor _editor;
    private readonly BookAnalysis _analysis;
    private readonly LatestRequest _load = new();
    private Dictionary<string, BookCast?> _casts = new(StringComparer.Ordinal);
    private IReadOnlyList<Character> _characters = [];

    /// <summary>The books of the list; null when the list is old.</summary>
    private IReadOnlyList<string>? _shown;

    private string? _project;

    /// <summary>Tells that the list is not complete; null when each checked book has its characters in it, or when there is no list.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasMissingBooks))]
    private string? _missingBooks;

    /// <summary>True while the drawer with the books and their chapters is open.</summary>
    [ObservableProperty]
    private bool _isChoosingChapters;

    internal CastingViewModel(IAppServices services, IDialogs dialogs, RunViewModel run)
    {
        _store = services.Data.Projects;
        _dialogs = dialogs;
        _host = services.SpeechHost;
        var model = new SharedCardModel(services.Data.Model, _host);
        _finder = new CastFinder(model, _store, TimeProvider.System);
        _editor = new CastEditor(_store, TimeProvider.System);
        _analysis = new BookAnalysis(model, _store, TimeProvider.System);
        Run = run;
        Run.PropertyChanged += OnRunChanged;
        Tree.ChecksChanged += (_, _) => OnChecksChanged();
        Cast.PropertyChanged += OnCastChanged;
    }

    /// <summary>The project has other characters.</summary>
    internal event EventHandler? ProjectChanged;

    public RunViewModel Run { get; }

    public BookTreeViewModel Tree { get; } = new();

    public CastViewModel Cast { get; } = new();

    public bool HasMissingBooks => MissingBooks is not null;

    /// <summary>Shows the books of the project. What the user left out before stays out.</summary>
    internal Task OpenAsync(string? project)
    {
        if (project != _project)
        {
            Tree.Show([]);
        }

        IsChoosingChapters = false;
        _project = project;
        return ShowBooksAsync();
    }

    /// <summary>Checks all chapters of the books with these titles, and no others.</summary>
    internal void Choose(IReadOnlyList<string> books) => Tree.SetChecks(b => books.Contains(b.Title));

    /// <summary>The list has only the checked books, so the characters can need the others too.</summary>
    internal void Select(IReadOnlyList<string> names)
    {
        if (!Cast.Select(names))
        {
            Tree.SetChecks(_ => true);
            Cast.Select(names);
        }
    }

    [RelayCommand]
    private void ShowChapters() => IsChoosingChapters = true;

    [RelayCommand]
    private void HideChapters() => IsChoosingChapters = false;

    private bool CanUseBook() => !Tree.IsEmpty && Run.IsIdle;

    private bool CanWrite() => CanUseBook() && Cast.GetChecked().Count > 0;

    /// <summary>Lists the characters that the checked books name, also in the chapters that are not checked.</summary>
    [RelayCommand(CanExecute = nameof(CanUseBook))]
    private Task FindAsync() => RunAsync(async (project, books, server, cancellationToken) =>
        Describe(await FindAsync(project, books, server, cancellationToken)));

    /// <summary>A book that has its list already costs nothing.</summary>
    private async Task<IReadOnlyList<BookCast>> FindAsync(
        string project, IReadOnlyList<BookChapters> books, ModelServer server, CancellationToken cancellationToken)
    {
        var casts = new List<BookCast>();
        foreach (BookChapters book in books)
        {
            casts.Add(await _finder.FindAsync(project, book.Book, server, Report, cancellationToken));
        }

        return casts;
    }

    /// <summary>Makes the lists of the checked books new. The old list of a book stays until its new one is complete.</summary>
    [RelayCommand(CanExecute = nameof(CanUseBook))]
    private async Task FindAgainAsync()
    {
        const string Message = "This makes the list of characters of each checked book again, and takes a few minutes for each book. "
            + "It replaces your merged and separated names. The profiles stay.";

        if (Tree.GetChecked().Count == 0 || await _dialogs.ConfirmAsync("Find characters again", Message, "Find again"))
        {
            await RunAsync(async (project, books, server, cancellationToken) =>
            {
                var casts = new List<BookCast>();
                foreach (BookChapters book in books)
                {
                    casts.Add(await _finder.FindAgainAsync(project, book.Book, server, Report, cancellationToken));
                }

                return Describe(casts);
            });
        }
    }

    /// <summary>For a character that the list has twice.</summary>
    [RelayCommand(CanExecute = nameof(CanUseBook))]
    private async Task MergeAsync(CastRowViewModel row)
    {
        CastRowViewModel[] others =
            [.. Cast.Rows.Where(r => r != row).OrderByDescending(r => SeriesCast.ShareAWord(r.Character, row.Character))];

        ChoiceItem[] items = [.. others.Select(r => r.Choice)];
        var choice = new ChoiceViewModel("Merge", $"Who is the same character as {row.Name}?", items, "Merge");
        await _dialogs.ShowChoiceAsync(choice);
        if (choice.Result is { } result)
        {
            CastRowViewModel other = others[Array.FindIndex(items, i => ReferenceEquals(i, result))];
            await EditAsync(
                $"{row.Name} and {other.Name} are one character now.",
                (project, books) => _editor.MergeAsync(project, books, row.Character, other.Character, CancellationToken.None));
        }
    }

    /// <summary>For a character that has the name of another one.</summary>
    [RelayCommand(CanExecute = nameof(CanUseBook))]
    private async Task SeparateAsync(CastRowViewModel row)
    {
        IReadOnlyList<string> words = SeriesCast.SeparableWords([.. ShownCasts().Select(b => b.Cast)], row.Character);
        if (words.Count == 0)
        {
            Run.Fail($"{row.Name} has no other name to separate.");
            return;
        }

        var choice = new ChoiceViewModel(
            "Separate", $"Which name is not {row.Name}?", [.. words.Select(w => new ChoiceItem(w, ""))], "Separate");

        await _dialogs.ShowChoiceAsync(choice);
        if (choice.Result is { } result)
        {
            await EditAsync(
                $"{result.Name} is a character of its own now.",
                (project, books) => _editor.SeparateAsync(project, books, row.Character, result.Name, CancellationToken.None));
        }
    }

    private async Task EditAsync(string done, Func<string, IReadOnlyList<(Book Book, BookCast Cast)>, Task> edit)
    {
        if (_project is not { } project)
        {
            return;
        }

        await Run.DoAsync("Saving the characters.", async () =>
        {
            await edit(project, ShownCasts());
            return done;
        });
        ProjectChanged?.Invoke(this, EventArgs.Empty);
        await ShowBooksAsync();
    }

    /// <summary>The lists that the rows come from.</summary>
    private List<(Book Book, BookCast Cast)> ShownCasts()
    {
        var casts = new List<(Book Book, BookCast Cast)>();
        foreach (string title in _shown ?? [])
        {
            if (_casts.GetValueOrDefault(title) is { } cast)
            {
                casts.Add((new Book(title), cast));
            }
        }

        return casts;
    }

    /// <summary>Reads the parts of the checked chapters that are about the checked characters.</summary>
    [RelayCommand(CanExecute = nameof(CanWrite))]
    private Task WriteAsync() => AnalyzeAsync(Cast.GetChecked());

    /// <summary>One profile, with no regard to the check marks of the characters.</summary>
    [RelayCommand(CanExecute = nameof(CanUseBook))]
    private Task WriteOneAsync(CastRowViewModel row) => AnalyzeAsync([row.Character]);

    /// <summary>Reads every word of the checked chapters, which also finds characters with few or no names.</summary>
    [RelayCommand(CanExecute = nameof(CanUseBook))]
    private Task ReadAllAsync() => AnalyzeAsync(characters: null);

    private Task AnalyzeAsync(IReadOnlyList<CastName>? characters) => RunAsync(async (project, books, server, cancellationToken) =>
    {
        // The words for a character are different in each book, and they are in the list of that book.
        if (characters is not null)
        {
            await FindAsync(project, books, server, cancellationToken);
        }

        return Describe(await _analysis.RunAsync(new AnalysisRequest(project, books, characters, server), Report, cancellationToken));
    });

    private async Task RunAsync(Func<string, IReadOnlyList<BookChapters>, ModelServer, CancellationToken, Task<string>> work)
    {
        IReadOnlyList<BookChapters> books = Tree.GetChecked();
        if (_project is not { } project || books.Count == 0)
        {
            Run.Fail("Check one or more chapters first.");
            IsChoosingChapters = true;
            return;
        }

        IsChoosingChapters = false;

        bool isDone = await Run.AskModelAsync(async (server, cancellationToken) =>
        {
            using IDisposable? reservation = _host.ReserveFor(server);
            return await work(project, books, server, cancellationToken);
        });

        if (isDone)
        {
            ProjectChanged?.Invoke(this, EventArgs.Empty);
            await ShowBooksAsync();
        }
    }

    private async Task ShowBooksAsync()
    {
        Func<bool> isLatest = _load.Start();
        string? project = _project;
        try
        {
            IReadOnlyList<BookChapters> books = await BookTreeViewModel.ReadAsync(_store, project);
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
        HashSet<ChapterRef> skipped = [.. Tree.Chapters.Where(c => !c.IsChecked).Select(c => c.Reference)];
        _characters = project is null ? [] : _store.GetCharacters(project);
        _casts = books.ToDictionary(b => b.Book.Title, b => _finder.GetSaved(project ?? "", b.Book, b.Chapters), StringComparer.Ordinal);
        BookViewModel[] rows = [.. books.Select(b => new BookViewModel(b.Book, [.. b.Chapters.Select(c => ChapterOf(project ?? "", b.Book, c))]))];
        foreach (ChapterViewModel chapter in rows.SelectMany(b => b.Chapters))
        {
            chapter.IsChecked = !skipped.Contains(chapter.Reference);
        }

        _shown = null;
        Tree.Show(rows);
        NotifyCommands();
    }

    private ChapterViewModel ChapterOf(string project, Book book, ChapterText text) =>
        new(book, Chapter.From(text)) { IsRead = _analysis.IsRead(project, book, text) };

    /// <summary>The list has the characters of the books with a checked chapter.</summary>
    private void OnChecksChanged()
    {
        string[] titles = [.. Tree.GetChecked().Select(b => b.Book.Title)];
        if (_shown is not null && titles.SequenceEqual(_shown))
        {
            return;
        }

        _shown = titles;
        Cast.Show(SeriesCast.Join([.. titles.Select(t => _casts.GetValueOrDefault(t)).OfType<BookCast>()]), _characters);
        string[] missing = [.. titles.Where(t => _casts.GetValueOrDefault(t) is null)];
        string subject = missing.Length == 1 ? missing[0] : $"{missing.Length} of the books";
        MissingBooks = missing.Length == 0 || Cast.IsEmpty ? null : $"The characters of {subject} are not in the list yet.";
    }

    private void NotifyCommands()
    {
        FindCommand.NotifyCanExecuteChanged();
        FindAgainCommand.NotifyCanExecuteChanged();
        MergeCommand.NotifyCanExecuteChanged();
        SeparateCommand.NotifyCanExecuteChanged();
        WriteCommand.NotifyCanExecuteChanged();
        WriteOneCommand.NotifyCanExecuteChanged();
        ReadAllCommand.NotifyCanExecuteChanged();
    }

    private void OnCastChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(CastViewModel.IsChecked))
        {
            WriteCommand.NotifyCanExecuteChanged();
        }
    }

    private void OnRunChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(RunViewModel.IsIdle))
        {
            NotifyCommands();
        }
    }

    private void Report(AnalysisProgress progress)
    {
        string step = $"{progress.Step} of {progress.Steps}";

        string status = progress.Stage switch
        {
            AnalysisStage.Names => $"Sorting the names of {progress.Subject}: group {step}.",
            AnalysisStage.Reading => $"Reading {progress.Subject}: passage {step}.",
            _ => $"Writing the profile of {progress.Subject}: {step}.",
        };

        Run.Report(status, progress.Step, progress.Steps);
        if (progress.Stage == AnalysisStage.Writing)
        {
            ProjectChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private static string Describe(IReadOnlyList<BookCast> casts)
    {
        int count = SeriesCast.Join(casts).Count;
        string subject = casts.Count == 1 ? "The book names" : $"The {casts.Count} books name";
        return $"{subject} {(count == 1 ? "1 character" : $"{count} characters")}. Check the ones that you want, and press Add selected.";
    }

    private static string Describe(AnalysisResult result)
    {
        string written = result.Written.Count == 0
            ? "Found nothing new for the profiles."
            : $"New or changed profiles: {string.Join(", ", result.Written)}.";

        string minor = result.Minor.Count == 0 ? "" : $" Too few facts for a profile: {string.Join(", ", result.Minor)}.";
        string failedText = $" The model gave no usable answer for {result.FailedPassages} passages. Run it again for these.";
        string failed = result.FailedPassages == 0 ? "" : failedText;
        return written + minor + failed;
    }
}
