using AudioBookGenerator.Core.Analysis;
using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Casting;

/// <summary>Saves the user's corrections of the characters that the books name.</summary>
public sealed class CastEditor(IProjectStore store, TimeProvider time)
{
    /// <summary>Both are characters of the joined list of these books.</summary>
    public Task MergeAsync(
        string project, IReadOnlyList<(Book Book, BookCast Cast)> books, CastName first, CastName second, CancellationToken cancellationToken) =>
        SaveAsync(project, books, SeriesCast.Merge([.. books.Select(b => b.Cast)], first, second), cancellationToken);

    /// <summary>The word is one of <see cref="SeriesCast.SeparableWords"/>.</summary>
    public async Task SeparateAsync(
        string project, IReadOnlyList<(Book Book, BookCast Cast)> books, CastName character, string word, CancellationToken cancellationToken)
    {
        var counts = new List<int>();
        foreach ((Book book, _) in books)
        {
            IReadOnlyList<ChapterText> chapters = await store.ReadChaptersAsync(project, book, cancellationToken);
            counts.Add(chapters.Sum(c => Mentions.CountOf(c.Text, word)));
        }

        await SaveAsync(project, books, SeriesCast.Separate([.. books.Select(b => b.Cast)], character, word, counts), cancellationToken);
    }

    private async Task SaveAsync(
        string project, IReadOnlyList<(Book Book, BookCast Cast)> books, IReadOnlyList<BookCast> edited, CancellationToken cancellationToken)
    {
        for (int i = 0; i < books.Count; i++)
        {
            (Book book, BookCast before) = books[i];
            BookCast cast = edited[i];
            if (cast != before)
            {
                await Saving.RunAsync(() => store.SaveCast(project, book, cast), time, cancellationToken);
            }
        }
    }
}
