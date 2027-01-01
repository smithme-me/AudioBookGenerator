namespace AudioBookGenerator.Data.Library;

/// <summary>Where the files of a project are. Each name is checked, so that a path stays in the library.</summary>
internal sealed class Folders(Func<string> library)
{
    public string Library => library();

    public string Project(string project) => Path.Combine(library(), FileNames.Check(project));

    public string Books(string project) => Path.Combine(Project(project), "Books");

    public string Book(string project, string title) => Path.Combine(Books(project), FileNames.Check(title));

    public string Characters(string project) => Path.Combine(Project(project), "Characters");

    public string Character(string project, string id) => Path.Combine(Characters(project), FileNames.Check(id));

    /// <summary>The chapter files of a book with their titles, in the order of the book.</summary>
    /// <remarks>A book in parts can have more than one "Chapter 1", and the rest of the app knows a chapter by its title.</remarks>
    public IReadOnlyList<(string Title, string File)> Chapters(string project, string book)
    {
        var chapters = new List<(string Title, string File)>();
        foreach (string file in Directory.EnumerateFiles(Book(project, book), "*.txt").Order(StringComparer.OrdinalIgnoreCase))
        {
            string title = TitleOf(Path.GetFileNameWithoutExtension(file));
            string unused = title;
            int number = 1;
            while (chapters.Exists(c => c.Title == unused))
            {
                number++;
                unused = $"{title} ({number})";
            }

            chapters.Add((unused, file));
        }

        return chapters;
    }

    public string ChapterFile(string project, ChapterRef chapter)
    {
        string? file = Chapters(project, chapter.Book).FirstOrDefault(c => c.Title == chapter.Chapter).File;
        return file ?? throw new DataException($"The file of the chapter {chapter.Chapter} is not there.", innerException: null);
    }

    /// <summary>The name of the chapter file without its extension, for the other files of the chapter.</summary>
    public string ChapterName(string project, ChapterRef chapter) => Path.GetFileNameWithoutExtension(ChapterFile(project, chapter));

    /// <summary>The name without the number that sorts the files; the user can add a file without a number.</summary>
    private static string TitleOf(string name)
    {
        int digits = name.TakeWhile(char.IsAsciiDigit).Count();
        return digits > 0 && name.AsSpan(digits).StartsWith(" - ", StringComparison.Ordinal) ? name[(digits + 3)..] : name;
    }
}
