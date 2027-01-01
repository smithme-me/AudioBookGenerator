using System.Collections.Concurrent;
using AudioBookGenerator.Data;

namespace AudioBookGenerator.Tests;

/// <summary>Projects in memory, with failures and waits that a test sets.</summary>
internal sealed class FakeProjectStore : IProjectStore
{
    private readonly Dictionary<string, List<Character>> _characters = new(StringComparer.Ordinal);
    private readonly Dictionary<(string Project, string Title), IReadOnlyList<ChapterText>> _books = [];
    private readonly Dictionary<(string Project, string Title, string Passage), PassageNotes> _notes = [];
    private readonly Dictionary<(string Project, string Title), BookCast> _casts = [];
    private readonly Dictionary<string, StoryTimeline> _timelines = new(StringComparer.Ordinal);
    private readonly Dictionary<string, IReadOnlyList<Rephrase>> _rephrases = new(StringComparer.Ordinal);

    /// <summary>Thrown by the next calls.</summary>
    public Exception? Error { get; set; }

    /// <summary>The title of a book whose folder cannot be opened or deleted, as when another program holds a file.</summary>
    public string? LockedBook { get; set; }

    /// <summary>Thrown by the next reads of a list of characters.</summary>
    public Exception? CastError { get; set; }

    /// <summary>The threads that read a list of characters.</summary>
    public ConcurrentBag<int> CastReaders { get; } = [];

    /// <summary>Reading chapters waits for this, so that a test decides when the answer arrives.</summary>
    public Task Gate { get; set; } = Task.CompletedTask;

    /// <summary>The number of next saves that fail, as when another program holds the file.</summary>
    public int FailingSaves { get; set; }

    public int Saves { get; private set; }

    public IReadOnlyList<string> GetProjects() => Checked(() => (IReadOnlyList<string>)[.. _characters.Keys]);

    public string CreateProject(string name) => Checked(() =>
        _characters.TryAdd(name, []) ? name : throw new DataException("There is already a project with this name.", innerException: null));

    public void DeleteProject(string project) => Checked(() => _characters.Remove(project));

    public string FolderOf(string project) => "library/" + project;

    public IReadOnlyList<Character> GetCharacters(string project) => Checked(() => (IReadOnlyList<Character>)[.. _characters[project]]);

    public Character SaveCharacter(string project, Character character) => Checked(() =>
    {
        CheckSave();
        Saves++;
        Character saved = character with { Id = character.Name };
        List<Character> cast = _characters[project];
        int index = cast.FindIndex(c => c.Id == character.Id);
        if (index < 0)
        {
            cast.Add(saved);
        }
        else
        {
            cast[index] = saved;
        }

        return saved;
    });

    public void DeleteCharacter(string project, string characterId) => Checked(() => _characters[project].RemoveAll(c => c.Id == characterId));

    public IReadOnlyList<Book> GetBooks(string project) => Checked(() =>
        (IReadOnlyList<Book>)[.. _books.Keys.Where(k => k.Project == project).Select(k => new Book(k.Title))]);

    public Task<Book> AddBookAsync(string project, string title, IReadOnlyList<ChapterText> chapters, CancellationToken cancellationToken) =>
        Task.FromResult(Checked(() => _books.TryAdd((project, title), chapters)
            ? new Book(title)
            : throw new DataException("The project already has this book.", innerException: null)));

    public void DeleteBook(string project, Book book) => Checked(() => _books.Remove((project, Unlocked(book))));

    public string FolderOfBook(string project, Book book) => Checked(() => $"library/{project}/{Unlocked(book)}");

    public string FileOfChapter(string project, ChapterRef chapter) => Checked(() => $"library/{project}/{chapter.Book}/{chapter.Chapter}.txt");

    public async Task<IReadOnlyList<ChapterText>> ReadChaptersAsync(string project, Book book, CancellationToken cancellationToken)
    {
        Exception? error = Error;
        await Gate;
        return error is null ? _books.GetValueOrDefault((project, book.Title), []) : throw error;
    }

    public IReadOnlyList<string> GetChapterTitles(string project, Book book) =>
        [.. _books.GetValueOrDefault((project, book.Title), []).Select(c => c.Title)];

    public PassageNotes? GetNotes(string project, Book book, string passageId) => _notes.GetValueOrDefault((project, book.Title, passageId));

    public IReadOnlyList<(string Id, PassageNotes Notes)> NotesOf(string project, Book book) =>
        [.. _notes.Where(n => n.Key.Project == project && n.Key.Title == book.Title).Select(n => (n.Key.Passage, n.Value))];

    public void SaveNotes(string project, Book book, string passageId, PassageNotes notes)
    {
        CheckSave();
        _notes[(project, book.Title, passageId)] = notes;
    }

    public BookCast? GetCast(string project, Book book)
    {
        CastReaders.Add(Environment.CurrentManagedThreadId);
        return CastError is null ? _casts.GetValueOrDefault((project, book.Title)) : throw CastError;
    }

    public void SaveCast(string project, Book book, BookCast cast)
    {
        CheckSave();
        _casts[(project, book.Title)] = cast;
    }

    public StoryTimeline GetTimeline(string project) => _timelines.GetValueOrDefault(project, new StoryTimeline());

    public void SaveTimeline(string project, StoryTimeline timeline) => Checked(() => _timelines[project] = timeline);

    public IReadOnlyList<Rephrase> GetRephrases(string project) => Checked(() => _rephrases.GetValueOrDefault(project, []));

    public void SaveRephrases(string project, IReadOnlyList<Rephrase> rephrases)
    {
        CheckSave();
        _rephrases[project] = rephrases;
    }

    private void CheckSave()
    {
        if (FailingSaves > 0)
        {
            FailingSaves--;
            throw new DataException("The file is in use.", innerException: null);
        }
    }

    private string Unlocked(Book book) =>
        book.Title == LockedBook ? throw new DataException($"{book.Title} is in use.", innerException: null) : book.Title;

    private T Checked<T>(Func<T> action) => Error is null ? action() : throw Error;
}
