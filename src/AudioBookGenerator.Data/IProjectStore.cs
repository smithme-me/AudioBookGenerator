namespace AudioBookGenerator.Data;

/// <summary>
/// The projects, which are folders that the user can open, copy and change (docs/user-guide.md). Each method throws
/// <see cref="DataException"/> when a file cannot be read or written.
/// </summary>
public interface IProjectStore
{
    IReadOnlyList<string> GetProjects();

    /// <summary>The name of the new project, without the characters that a folder name cannot have.</summary>
    /// <exception cref="DataException">There is a project with this name.</exception>
    string CreateProject(string name);

    /// <summary>Deletes the folder with all of its books and characters.</summary>
    void DeleteProject(string project);

    string FolderOf(string project);

    IReadOnlyList<Character> GetCharacters(string project);

    /// <summary>The id is new after a change of the name, because the folder gets the name of the character.</summary>
    Character SaveCharacter(string project, Character character);

    /// <summary>Deletes the folder of the character, also the files that the user put there.</summary>
    void DeleteCharacter(string project, string characterId);

    IReadOnlyList<Book> GetBooks(string project);

    /// <summary>Writes a file for each chapter. It never replaces a book, because the user can have corrected its files.</summary>
    /// <exception cref="DataException">There is a book with this title.</exception>
    Task<Book> AddBookAsync(string project, string title, IReadOnlyList<ChapterText> chapters, CancellationToken cancellationToken);

    void DeleteBook(string project, Book book);

    /// <exception cref="DataException">The folder is not there.</exception>
    string FolderOfBook(string project, Book book);

    /// <summary>The text file of a chapter, which the user can correct.</summary>
    /// <exception cref="DataException">The file is not there.</exception>
    string FileOfChapter(string project, ChapterRef chapter);

    /// <summary>The titles that <see cref="ReadChaptersAsync"/> gives, without the texts.</summary>
    IReadOnlyList<string> GetChapterTitles(string project, Book book);

    Task<IReadOnlyList<ChapterText>> ReadChaptersAsync(string project, Book book, CancellationToken cancellationToken);

    /// <summary>What the model found in a passage; null when it has not read that passage.</summary>
    PassageNotes? GetNotes(string project, Book book, string passageId);

    void SaveNotes(string project, Book book, string passageId, PassageNotes notes);

    /// <summary>Null until the names of the book are found.</summary>
    BookCast? GetCast(string project, Book book);

    void SaveCast(string project, Book book, BookCast cast);

    /// <summary>Empty until the user adds an event.</summary>
    StoryTimeline GetTimeline(string project);

    void SaveTimeline(string project, StoryTimeline timeline);

    /// <summary>In the order of the user; empty until the user adds one.</summary>
    IReadOnlyList<Rephrase> GetRephrases(string project);

    void SaveRephrases(string project, IReadOnlyList<Rephrase> rephrases);
}
