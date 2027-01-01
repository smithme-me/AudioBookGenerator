using System.Globalization;

namespace AudioBookGenerator.Data.Library;

/// <summary>A folder for each project, with a folder for each book and for each character.</summary>
internal sealed class FileProjectStore(Folders folders) : IProjectStore
{
    private const string ProfileFile = "profile.json";

    public IReadOnlyList<string> GetProjects() => FileGuard.Run("The projects could not be read", () => FoldersIn(folders.Library));

    public string CreateProject(string name) => FileGuard.Run("The project could not be created", () =>
    {
        string project = FileNames.Safe(name);
        string folder = FolderOf(project);
        if (Path.Exists(folder))
        {
            throw new DataException($"There is already a project with the name {project}.", innerException: null);
        }

        Directory.CreateDirectory(folders.Books(project));
        Directory.CreateDirectory(folders.Characters(project));
        return project;
    });

    public void DeleteProject(string project) => FileGuard.Run("The project could not be deleted", () => DeleteFolder(FolderOf(project)));

    public string FolderOf(string project) => folders.Project(project);

    public IReadOnlyList<Character> GetCharacters(string project) => FileGuard.Run("The characters could not be read", () =>
    {
        // A folder without a profile is one that the user made, so it is not a character.
        IEnumerable<string> ids = FoldersIn(folders.Characters(project)).Where(id => File.Exists(ProfileOf(project, id)));
        return (IReadOnlyList<Character>)[.. ids.Select(id => JsonFile.Read(ProfileOf(project, id), JsonFile.Types.Character) with { Id = id })];
    });

    public Character SaveCharacter(string project, Character character) => FileGuard.Run("The character could not be saved", () =>
    {
        Character saved = character;
        if (character.Id.Length == 0 || !FileNames.IsFor(character.Id, character.Name))
        {
            saved = character with { Id = FileNames.Unused(folders.Characters(project), character.Name) };
            if (character.Id.Length > 0 && Directory.Exists(folders.Character(project, character.Id)))
            {
                Directory.Move(folders.Character(project, character.Id), folders.Character(project, saved.Id));
            }
        }

        JsonFile.Write(ProfileOf(project, saved.Id), saved, JsonFile.Types.Character);
        return saved;
    });

    public void DeleteCharacter(string project, string characterId) =>
        FileGuard.Run("The character could not be deleted", () => DeleteFolder(folders.Character(project, characterId)));

    public IReadOnlyList<Book> GetBooks(string project) => FileGuard.Run("The books could not be read", () =>
        (IReadOnlyList<Book>)[.. FoldersIn(folders.Books(project)).Select(name => new Book(name))]);

    public Task<Book> AddBookAsync(string project, string title, IReadOnlyList<ChapterText> chapters, CancellationToken cancellationToken) =>
        FileGuard.RunAsync("The book could not be saved", async () =>
        {
            var book = new Book(FileNames.Safe(title));
            string folder = folders.Book(project, book.Title);
            if (Path.Exists(folder))
            {
                throw new DataException($"The project already has a book with the title {book.Title}.", innerException: null);
            }

            // A folder that is not complete never looks like a book: it gets its name after the last chapter.
            string work = Path.Combine(FolderOf(project), "New book.tmp");
            DeleteFolder(work);
            Directory.CreateDirectory(work);
            int digits = Math.Max(2, chapters.Count.ToString(CultureInfo.InvariantCulture).Length);
            for (int i = 0; i < chapters.Count; i++)
            {
                string number = (i + 1).ToString("D" + digits.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
                string file = Path.Combine(work, $"{number} - {FileNames.Safe(chapters[i].Title)}.txt");
                await File.WriteAllTextAsync(file, chapters[i].Text, cancellationToken);
            }

            Directory.CreateDirectory(folders.Books(project));
            Directory.Move(work, folder);
            return book;
        });

    public void DeleteBook(string project, Book book) =>
        FileGuard.Run("The book could not be deleted", () => DeleteFolder(folders.Book(project, book.Title)));

    public string FolderOfBook(string project, Book book)
    {
        string folder = folders.Book(project, book.Title);
        return Directory.Exists(folder) ? folder : throw new DataException($"The folder of {book.Title} is not there.", innerException: null);
    }

    public string FileOfChapter(string project, ChapterRef chapter) =>
        FileGuard.Run("The chapter could not be found", () => folders.ChapterFile(project, chapter));

    public IReadOnlyList<string> GetChapterTitles(string project, Book book) =>
        FileGuard.Run<IReadOnlyList<string>>("The book could not be read", () =>
            [.. folders.Chapters(project, book.Title).Select(c => c.Title)]);

    public Task<IReadOnlyList<ChapterText>> ReadChaptersAsync(string project, Book book, CancellationToken cancellationToken) =>
        FileGuard.RunAsync("The book could not be read", async () =>
        {
            var chapters = new List<ChapterText>();
            foreach ((string title, string file) in folders.Chapters(project, book.Title))
            {
                string text = await File.ReadAllTextAsync(file, cancellationToken);
                chapters.Add(new ChapterText(title, text.ReplaceLineEndings("\n")));
            }

            return (IReadOnlyList<ChapterText>)chapters;
        });

    public PassageNotes? GetNotes(string project, Book book, string passageId) => FileGuard.Run("The notes about the book could not be read", () =>
    {
        string file = NotesOf(project, book, passageId);
        return File.Exists(file) ? JsonFile.Read(file, JsonFile.Types.PassageNotes) : null;
    });

    public void SaveNotes(string project, Book book, string passageId, PassageNotes notes) =>
        FileGuard.Run("The notes about the book could not be saved", () =>
            JsonFile.Write(NotesOf(project, book, passageId), notes, JsonFile.Types.PassageNotes));

    public BookCast? GetCast(string project, Book book) => FileGuard.Run("The characters of the book could not be read", () =>
    {
        string file = CastOf(project, book);
        return File.Exists(file) ? JsonFile.Read(file, JsonFile.Types.BookCast) : null;
    });

    public void SaveCast(string project, Book book, BookCast cast) =>
        FileGuard.Run("The characters of the book could not be saved", () => JsonFile.Write(CastOf(project, book), cast, JsonFile.Types.BookCast));

    public StoryTimeline GetTimeline(string project) => FileGuard.Run("The timeline could not be read", () =>
    {
        string file = TimelineOf(project);
        return File.Exists(file) ? JsonFile.Read(file, JsonFile.Types.StoryTimeline) : new StoryTimeline();
    });

    public void SaveTimeline(string project, StoryTimeline timeline) =>
        FileGuard.Run("The timeline could not be saved", () => JsonFile.Write(TimelineOf(project), timeline, JsonFile.Types.StoryTimeline));

    public IReadOnlyList<Rephrase> GetRephrases(string project) => FileGuard.Run<IReadOnlyList<Rephrase>>("The rephrases could not be read", () =>
    {
        // The user can edit the file, and a list in JSON can have a null.
        string file = RephrasesOf(project);
        return File.Exists(file) ? [.. JsonFile.Read(file, JsonFile.Types.IReadOnlyListRephrase).Where(r => r is not null)] : [];
    });

    public void SaveRephrases(string project, IReadOnlyList<Rephrase> rephrases) =>
        FileGuard.Run("The rephrases could not be saved", () =>
            JsonFile.Write(RephrasesOf(project), rephrases, JsonFile.Types.IReadOnlyListRephrase));

    private string ProfileOf(string project, string id) => Path.Combine(folders.Character(project, id), ProfileFile);

    private string TimelineOf(string project) => Path.Combine(FolderOf(project), "timeline.json");

    private string RephrasesOf(string project) => Path.Combine(FolderOf(project), "rephrases.json");

    private string CastOf(string project, Book book) => Path.Combine(folders.Book(project, book.Title), "Analysis", "cast.json");

    private string NotesOf(string project, Book book, string passageId) =>
        Path.Combine(folders.Book(project, book.Title), "Analysis", FileNames.Check(passageId) + ".json");

    private static IReadOnlyList<string> FoldersIn(string folder)
    {
        IEnumerable<string> names = Directory.Exists(folder) ? Directory.EnumerateDirectories(folder).Select(Path.GetFileName).OfType<string>() : [];
        return [.. names.Order(StringComparer.CurrentCultureIgnoreCase)];
    }

    private static void DeleteFolder(string folder)
    {
        if (Directory.Exists(folder))
        {
            AllowDelete(new DirectoryInfo(folder));
            Directory.Delete(folder, recursive: true);
        }
    }

    /// <summary>OneDrive marks its folders as read-only, and Windows deletes nothing that is read-only.</summary>
    private static void AllowDelete(DirectoryInfo folder)
    {
        folder.Attributes &= ~FileAttributes.ReadOnly;

        // The target of a link is not a part of the folder, so it stays as it is.
        foreach (FileSystemInfo item in folder.EnumerateFileSystemInfos().Where(i => i.LinkTarget is null))
        {
            if (item is DirectoryInfo inner)
            {
                AllowDelete(inner);
            }
            else
            {
                item.Attributes &= ~FileAttributes.ReadOnly;
            }
        }
    }
}
