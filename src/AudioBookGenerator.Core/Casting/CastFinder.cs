using System.Security.Cryptography;
using System.Text;
using AudioBookGenerator.Core.Analysis;
using AudioBookGenerator.Data;

namespace AudioBookGenerator.Core.Casting;

/// <summary>
/// Makes the list of the characters of a book. The app finds the names itself, and the model only says what they mean, so
/// this takes minutes and not hours.
/// </summary>
public sealed class CastFinder(ILanguageModel model, IProjectStore store, TimeProvider time)
{
    private const int NamesOfAQuestion = 40;

    /// <summary>Part of the id of a cast. A new version makes a new cast for all books.</summary>
    private const string Version = "1";

    /// <summary>The saved cast when the text of the book is still the same.</summary>
    public BookCast? GetSaved(string project, Book book, IReadOnlyList<ChapterText> chapters) =>
        store.GetCast(project, book) is { } cast && cast.TextId == IdOf(chapters) ? cast : null;

    /// <summary>Gives the saved cast when there is one, and else reads all chapters of the book.</summary>
    public async Task<BookCast> FindAsync(
        string project, Book book, ModelServer server, Action<AnalysisProgress> report, CancellationToken cancellationToken)
    {
        IReadOnlyList<ChapterText> chapters = await store.ReadChaptersAsync(project, book, cancellationToken);
        return GetSaved(project, book, chapters) ?? await FindAsync(project, book, chapters, server, report, cancellationToken);
    }

    /// <summary>Replaces the saved cast, also the user's corrections. A run that stops keeps the old one.</summary>
    public async Task<BookCast> FindAgainAsync(
        string project, Book book, ModelServer server, Action<AnalysisProgress> report, CancellationToken cancellationToken)
    {
        IReadOnlyList<ChapterText> chapters = await store.ReadChaptersAsync(project, book, cancellationToken);
        return await FindAsync(project, book, chapters, server, report, cancellationToken);
    }

    private async Task<BookCast> FindAsync(
        string project,
        Book book,
        IReadOnlyList<ChapterText> chapters,
        ModelServer server,
        Action<AnalysisProgress> report,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<NameUse> uses = await Task.Run(() => NameScan.Find(chapters), cancellationToken);
        NameUse[][] groups = [.. CastBuilder.InOrder(uses).Chunk(NamesOfAQuestion)];
        var meanings = new List<NameMeaning>();
        for (int i = 0; i < groups.Length; i++)
        {
            NameUse[] group = groups[i];
            report(new AnalysisProgress(AnalysisStage.Names, i + 1, groups.Length, book.Title));
            meanings.AddRange(await Questions.AskAsync(
                model, server, CastQuestions.ForNames(group), json => CastQuestions.ReadNames(json, group), cancellationToken));
        }

        IReadOnlyList<(string First, string Second)> same = await JoinAsync(chapters, CastBuilder.Alike(uses, meanings), server, cancellationToken);
        var cast = new BookCast(IdOf(chapters), CastBuilder.Build(uses, meanings, same));
        await Saving.RunAsync(() => store.SaveCast(project, book, cast), time, cancellationToken);
        return cast;
    }

    /// <summary>Gives the pairs that are one character.</summary>
    private async Task<IReadOnlyList<(string First, string Second)>> JoinAsync(
        IReadOnlyList<ChapterText> chapters,
        IReadOnlyList<(NameUse First, NameUse Second)> pairs,
        ModelServer server,
        CancellationToken cancellationToken)
    {
        if (pairs.Count == 0)
        {
            return [];
        }

        ModelQuestion question = CastQuestions.ForPairs(pairs, [.. pairs.Select(p => Mentions.Together(chapters, p.First.Word, p.Second.Word))]);

        IReadOnlyList<int> same = await Questions.AskAsync(
            model, server, question, json => CastQuestions.ReadPairs(json, pairs.Count), cancellationToken);

        return [.. same.Select(i => (pairs[i].First.Word, pairs[i].Second.Word))];
    }

    private static string IdOf(IReadOnlyList<ChapterText> chapters)
    {
        string text = string.Join('\n', chapters.Select(c => c.Text));
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(Version + text)))[..32];
    }
}
