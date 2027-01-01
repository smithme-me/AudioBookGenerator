using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Books;

/// <summary>Makes the chapter files of a book. The app and the command-line tool both use it, so their files are the same.</summary>
public static class BookImport
{
    public static async Task<ImportPlan> ReadAsync(IBookReader reader, string path, CancellationToken cancellationToken)
    {
        SourceText source = await reader.ReadAsync(path, cancellationToken);
        return new ImportPlan(source.Title, [.. BookParts.Chapters(source.Text).Select(Chapter.From)]);
    }

    public static Task<Book> SaveAsync(IProjectStore store, string project, ImportPlan plan, CancellationToken cancellationToken) =>
        store.AddBookAsync(project, plan.Title, [.. plan.Chapters.Select(c => c.Text)], cancellationToken);
}
